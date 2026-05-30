using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace DvdBurner.Services;

/// <summary>
/// Represents one physical DVD recorder visible to IMAPI2.
/// </summary>
public sealed record Recorder(string UniqueId, string VolumePath, string DisplayName);

/// <summary>
/// Builds a UDF/ISO9660 disc image from a VIDEO_TS folder and either burns it
/// to a physical recorder or writes it to an .iso file.
///
/// Uses late-bound COM (dynamic) with the system-registered IMAPI2 CLSIDs to
/// avoid tlbimp / COMReference limitations in modern .NET SDK builds.
/// </summary>
public sealed class DvdBurnService
{
    // COM CLSIDs (registered by Windows, verified in registry)
    private static readonly Guid ClsidDiscMaster2      = new("2735412A-7F64-5B0F-8F00-5D77AFBE261E");
    private static readonly Guid ClsidDiscRecorder2    = new("2735412B-7F64-5B0F-8F00-5D77AFBE261E");
    private static readonly Guid ClsidFileSystemImage  = new("2C941FC5-975B-59BE-A960-9A2A262853A5");
    private static readonly Guid ClsidDiscFormat2Data  = new("27354153-9F64-5B0F-8F00-5D77AFBE261E");

    // IID for the DDiscFormat2DataEvents dispatch-events interface
    private static readonly Guid IidDiscFormat2DataEvents = new("27354137-7F64-5B0F-8F00-5D77AFBE261E");
    // DISPID of DDiscFormat2DataEvents::Update
    private const int DispidUpdate = 0x200;

    private const string ClientName = "DvdBurner";

    private static dynamic CreateCom(Guid clsid) =>
        Activator.CreateInstance(Type.GetTypeFromCLSID(clsid, true)!)!;

    // -----------------------------------------------------------------------
    // Recorder enumeration
    // -----------------------------------------------------------------------

    public static IReadOnlyList<Recorder> GetRecorders()
    {
        var list = new List<Recorder>();
        try
        {
            dynamic master = CreateCom(ClsidDiscMaster2);
            int count = master.Count;
            for (int i = 0; i < count; i++)
            {
                string id = (string)master[i];
                dynamic rec = CreateCom(ClsidDiscRecorder2);
                rec.InitializeDiscRecorder(id);
                string vol = id;
                try
                {
                    object[] vols = (object[])rec.VolumePathNames;
                    if (vols.Length > 0) vol = (string)vols[0];
                }
                catch { }
                string product = string.Empty;
                try { product = ((string)rec.ProductId).Trim(); } catch { }
                string name = $"{vol.TrimEnd('\\')} — {(string.IsNullOrEmpty(product) ? id : product)}";
                list.Add(new Recorder(id, vol, name));
                Marshal.ReleaseComObject(rec);
            }
            Marshal.ReleaseComObject(master);
        }
        catch { /* No burners present — return empty list */ }
        return list;
    }

    // -----------------------------------------------------------------------
    // Shared: build a UDF/ISO9660 IStream from the VIDEO_TS parent folder
    // -----------------------------------------------------------------------

    private static System.Runtime.InteropServices.ComTypes.IStream BuildImage(
        string dvdFolder, string volumeLabel, string? recorderUniqueId)
    {
        dynamic fsi = CreateCom(ClsidFileSystemImage);
        fsi.VolumeName = volumeLabel;
        // FsiFileSystemUDF | FsiFileSystemISO9660 = 4 | 1 = 5
        fsi.FileSystemsToCreate = 5;

        if (recorderUniqueId is not null)
        {
            dynamic rec = CreateCom(ClsidDiscRecorder2);
            rec.InitializeDiscRecorder(recorderUniqueId);
            fsi.ChooseImageDefaults(rec);
            Marshal.ReleaseComObject(rec);
        }
        else
        {
            // No recorder: IMAPI2 defaults to a small limit. Set to DVD-9 capacity
            // (dual-layer, ~8.5 GiB) so large VIDEO_TS trees don't exceed the limit.
            fsi.FreeMediaBlocks = 4_173_824;
        }

        fsi.Root.AddTree(dvdFolder, false);

        dynamic result = fsi.CreateResultImage();
        // The ImageStream is a COM IStream — QI to the .NET ComTypes definition
        return (System.Runtime.InteropServices.ComTypes.IStream)result.ImageStream;
    }

    // -----------------------------------------------------------------------
    // Burn to physical recorder
    // -----------------------------------------------------------------------

    public static async Task BurnAsync(
        string            dvdFolder,
        Recorder          target,
        string            volumeLabel,
        IProgress<(int pct, string msg)> progress,
        CancellationToken ct)
    {
        await Task.Run(() =>
        {
            var imageStream = BuildImage(dvdFolder, volumeLabel, target.UniqueId);

            dynamic writer = CreateCom(ClsidDiscFormat2Data);
            dynamic rec    = CreateCom(ClsidDiscRecorder2);
            rec.InitializeDiscRecorder(target.UniqueId);

            writer.Recorder             = rec;
            writer.ClientName           = ClientName;
            writer.ForceMediaToBeClosed = true;

            // Subscribe to Update event via COM connection points
            Action<object, object> updateHandler = (_, args) =>
            {
                try
                {
                    dynamic a     = args;
                    int total     = (int)a.TotalSectorsOnMedia;
                    int written   = (int)a.LastWrittenLba;
                    int elapsed   = (int)a.ElapsedTime;
                    int pct       = total > 0 ? (int)((double)written / total * 100) : 0;
                    progress.Report((Math.Clamp(pct, 0, 99),
                        $"Writing... {pct}%  ({elapsed}s elapsed)"));
                }
                catch { }
            };

            ComEventsHelper.Combine(writer, IidDiscFormat2DataEvents, DispidUpdate,
                (Action<object, object>)updateHandler);

            ct.ThrowIfCancellationRequested();

            try
            {
                writer.Write(imageStream);
            }
            finally
            {
                ComEventsHelper.Remove(writer, IidDiscFormat2DataEvents, DispidUpdate,
                    (Action<object, object>)updateHandler);
                Marshal.ReleaseComObject(imageStream);
                Marshal.ReleaseComObject(writer);
                Marshal.ReleaseComObject(rec);
            }

            progress.Report((100, "Burn complete."));
        }, ct);
    }

    // -----------------------------------------------------------------------
    // Write ISO to file (test path — no disc/burner needed)
    // -----------------------------------------------------------------------

    public static async Task CreateIsoAsync(
        string            dvdFolder,
        string            isoPath,
        string            volumeLabel,
        IProgress<(int pct, string msg)> progress,
        CancellationToken ct)
    {
        await Task.Run(async () =>
        {
            progress.Report((0, "Building disc image..."));
            var istream = BuildImage(dvdFolder, volumeLabel, null);

            // Get total size from IStream.Stat
            istream.Stat(out STATSTG stat, 1 /*STATFLAG_NONAME*/);
            long totalBytes = stat.cbSize;

            progress.Report((5, $"Writing ISO to {isoPath}... ({totalBytes / 1024 / 1024} MiB total)"));

            using var fs = new FileStream(isoPath, FileMode.Create, FileAccess.Write,
                FileShare.None, 1024 * 1024);

            byte[]  buf     = new byte[1024 * 1024]; // 1 MiB chunks
            long    written = 0;
            IntPtr  pcbRead = Marshal.AllocHGlobal(sizeof(int));
            try
            {
                while (written < totalBytes)
                {
                    ct.ThrowIfCancellationRequested();
                    int requested = (int)Math.Min(buf.Length, totalBytes - written);
                    istream.Read(buf, requested, pcbRead);
                    int got = Marshal.ReadInt32(pcbRead);
                    if (got <= 0) break;
                    await fs.WriteAsync(buf.AsMemory(0, got), ct);
                    written += got;
                    int pct = (int)(5 + written * 90.0 / totalBytes);
                    progress.Report((pct,
                        $"ISO: {written / 1024 / 1024} / {totalBytes / 1024 / 1024} MiB"));
                }
            }
            finally
            {
                Marshal.FreeHGlobal(pcbRead);
                Marshal.ReleaseComObject(istream);
            }

            progress.Report((100, $"ISO created: {isoPath}"));
        }, ct);
    }
}
