using System.Diagnostics;
using DvdBurner.Models;

namespace DvdBurner.Services;

/// <summary>
/// Wraps dvdauthor to produce a VIDEO_TS folder from a DVD-compliant MPEG-2 file.
/// Runs two passes: title (-t) then table-of-contents (-T).
/// </summary>
public sealed class DvdAuthorService
{
    private readonly ToolLocator _tools;

    public DvdAuthorService(ToolLocator tools) => _tools = tools;

    /// <summary>
    /// Builds a DVD structure under <paramref name="outputDir"/>.
    /// Produces <c>outputDir\VIDEO_TS</c> and <c>outputDir\AUDIO_TS</c>.
    /// </summary>
    public async Task AuthorAsync(
        string            mpgPath,
        string            outputDir,
        VideoFormat       format,
        IProgress<string> log,
        CancellationToken ct)
    {
        Directory.CreateDirectory(outputDir);

        // dvdauthor (Cygwin build) requires XML input via -f; command-line arg
        // parsing fails with "bad version of getopt" when launched from Windows.
        string dest = outputDir.Replace('\\', '/');
        string vob  = Path.GetFullPath(mpgPath).Replace('\\', '/');

        // Pass 1: add title
        string titleXml = $"""
            <dvdauthor dest="{dest}">
              <titleset>
                <titles>
                  <pgc>
                    <vob file="{vob}" />
                  </pgc>
                </titles>
              </titleset>
            </dvdauthor>
            """;
        await RunDvdAuthorWithXmlAsync(titleXml, format, log, ct);

        ct.ThrowIfCancellationRequested();

        // Pass 2: write table of contents
        string tocXml = $"""
            <dvdauthor dest="{dest}">
              <vmgm />
            </dvdauthor>
            """;
        await RunDvdAuthorWithXmlAsync(tocXml, format, log, ct);
    }

    private async Task RunDvdAuthorWithXmlAsync(
        string            xml,
        VideoFormat       format,
        IProgress<string> log,
        CancellationToken ct)
    {
        string xmlPath = Path.Combine(Path.GetTempPath(), $"dvdauthor_{Guid.NewGuid():N}.xml");
        try
        {
            await File.WriteAllTextAsync(xmlPath, xml, ct);
            await RunDvdAuthorAsync($"-x \"{xmlPath}\"", format, log, ct);
        }
        finally
        {
            try { File.Delete(xmlPath); } catch { }
        }
    }

    private async Task RunDvdAuthorAsync(
        string            args,
        VideoFormat       format,
        IProgress<string> log,
        CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName               = _tools.DvdAuthorPath,
            Arguments              = args,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
            CreateNoWindow         = true
        };
        // dvdauthor requires VIDEO_FORMAT env var
        psi.Environment["VIDEO_FORMAT"] = format.ToDvdAuthorEnv();

        using var proc = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start dvdauthor.");

        ct.Register(() => { try { proc.Kill(entireProcessTree: true); } catch { } });

        // Read both streams concurrently to avoid deadlocks
        var stdoutTask = ReadAndLogAsync(proc.StandardOutput, log, ct);
        var stderrTask = ReadAndLogAsync(proc.StandardError,  log, ct);
        await Task.WhenAll(stdoutTask, stderrTask);

        await proc.WaitForExitAsync(ct);

        ct.ThrowIfCancellationRequested();
        if (proc.ExitCode != 0)
            throw new InvalidOperationException(
                $"dvdauthor exited with code {proc.ExitCode}.");
    }

    private static async Task ReadAndLogAsync(
        System.IO.StreamReader reader,
        IProgress<string>      log,
        CancellationToken      ct)
    {
        string? line;
        while ((line = await reader.ReadLineAsync(ct)) is not null)
            log.Report(line);
    }
}
