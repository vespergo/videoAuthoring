using System.Security.Cryptography;
using System.Text;
using DvdBurner.Models;
using DvdBurner.Services;

namespace DvdBurner;

public partial class MainForm : Form
{
    // ── sentinel value for the "Create ISO" target ────────────────────────
    private const string IsoTargetLabel = "Create ISO image…";

    private readonly ToolLocator      _tools   = new();
    private readonly FfmpegService    _ffmpeg;
    private readonly DvdAuthorService _author;

    private CancellationTokenSource? _cts;

    public MainForm()
    {
        InitializeComponent();
        _ffmpeg = new FfmpegService(_tools);
        _author = new DvdAuthorService(_tools);

        Load += MainForm_Load;
    }

    // ── startup ───────────────────────────────────────────────────────────

    private void MainForm_Load(object? sender, EventArgs e)
    {
        RefreshRecorders();
        CheckTools();
    }

    private void CheckTools()
    {
        string? msg = _tools.GetMissingToolsMessage();
        if (msg is not null)
        {
            AppendLog("WARNING: " + msg);
            btnStart.Enabled = false;
        }
        else
        {
            AppendLog("All tools found. Ready.");
            btnStart.Enabled = true;
        }
    }

    private void RefreshRecorders()
    {
        cboTarget.Items.Clear();
        var recorders = DvdBurnService.GetRecorders();
        foreach (var r in recorders)
            cboTarget.Items.Add(r);
        cboTarget.Items.Add(IsoTargetLabel);
        cboTarget.SelectedIndex = cboTarget.Items.Count - 1; // default to ISO
        cboTarget.DisplayMember = nameof(Recorder.DisplayName);
    }

    // ── event handlers ────────────────────────────────────────────────────

    private void BtnBrowse_Click(object? sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog
        {
            Title  = "Select AVI file",
            Filter = "All Files(*.*)|*.*"
        };
        if (dlg.ShowDialog() == DialogResult.OK)
            txtInput.Text = dlg.FileName;
    }

    private void BtnRefresh_Click(object? sender, EventArgs e) => RefreshRecorders();

    private void BtnStart_Click(object? sender, EventArgs e)
    {
        string input = txtInput.Text.Trim();
        if (string.IsNullOrEmpty(input) || !File.Exists(input))
        {
            MessageBox.Show("Please select a valid AVI file.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (cboTarget.SelectedItem is null)
        {
            MessageBox.Show("Please select a burn target.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        StartJob(input);
    }

    private void BtnCancel_Click(object? sender, EventArgs e)
    {
        _cts?.Cancel();
        btnCancel.Enabled = false;
        AppendLog("Cancelling…");
    }

    // ── job orchestration ─────────────────────────────────────────────────

    private async void StartJob(string inputPath)
    {
        SetUiBusy(true);
        txtLog.Clear();
        progressBar.Value = 0;

        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        string tempDir   = Path.Combine(Environment.CurrentDirectory,
            "DvdBurner", $"run_{Path.GetRandomFileName()}");
        string authorDir = Path.Combine(tempDir, "authored");

        try
        {
            Directory.CreateDirectory(tempDir);

            // Collect settings from UI
            VideoFormat fmt    = rdoNtsc.Checked ? VideoFormat.Ntsc : VideoFormat.Pal;
            AspectRatio aspect = cboAspect.SelectedIndex == 1
                ? AspectRatio.SixteenNine
                : AspectRatio.FourThree;
            bool fitDisc = chkFitDisc.Checked;

            // ── Stage 1: probe duration ───────────────────────────────────
            ReportStatus(JobStage.Probing, "Probing input file…", 0);
            double duration = await _ffmpeg.GetDurationSecondsAsync(inputPath, ct);
            AppendLog($"Duration: {TimeSpan.FromSeconds(duration):hh\\:mm\\:ss}");

            // ── Stage 2: transcode (0→60%) ────────────────────────────────
            // The transcode is slow; cache it by (input identity + format + aspect
            // + fitToDisc) so iterating on later stages doesn't re-transcode.
            // Cache auto-invalidates when the source's size or last-write-time changes.
            string mpgPath = GetCachedMpgPath(inputPath, fmt, aspect, fitDisc);
            if (File.Exists(mpgPath) && new FileInfo(mpgPath).Length > 0)
            {
                ReportStatus(JobStage.Transcoding, "Using cached transcode.", 60);
                AppendLog($"Using cached transcode: {mpgPath}");
                AppendLog("(delete that file to force a fresh transcode)");
                SetProgress(60);
            }
            else
            {
                ReportStatus(JobStage.Transcoding, "Transcoding to MPEG-2…", 1);
                var xcodeProg = new Progress<(int pct, string line)>(t =>
                {
                    if (t.pct >= 0)
                        SetProgress((int)(t.pct * 0.60));
                    AppendLog(t.line);
                });
                // Transcode to a side-car temp file first; only move to the cache
                // path after ffmpeg exits 0, so a cancelled run never leaves a
                // truncated .mpg behind.
                string tmpMpg = mpgPath + ".tmp";
                await _ffmpeg.TranscodeAsync(
                    inputPath, tmpMpg, fmt, aspect,
                    duration, fitDisc, xcodeProg, ct);
                File.Move(tmpMpg, mpgPath, overwrite: true);
                SetProgress(60);
            }

            // ── Stage 3: author (60→70%) ──────────────────────────────────
            ReportStatus(JobStage.Authoring, "Authoring DVD structure…", 60);
            var authorLog = new Progress<string>(line =>
            {
                AppendLog(line);
                SetProgress(65); // indeterminate — just bump to midpoint
            });
            await _author.AuthorAsync(mpgPath, authorDir, fmt, authorLog, ct);
            SetProgress(70);

            // ── Stage 4: burn or ISO (70→100%) ───────────────────────────
            var burnProg = new Progress<(int pct, string msg)>(t =>
            {
                SetProgress(70 + (int)(t.pct * 0.30));
                ReportStatus(JobStage.Burning, t.msg, 70 + (int)(t.pct * 0.30));
            });

            if (cboTarget.SelectedItem is Recorder recorder)
            {
                ReportStatus(JobStage.Burning, $"Burning to {recorder.DisplayName}…", 70);
                await DvdBurnService.BurnAsync(
                    authorDir, recorder, "DVD_VIDEO", burnProg, ct);
            }
            else
            {
                // "Create ISO image…"
                string isoPath = await PickIsoSavePathAsync();
                if (string.IsNullOrEmpty(isoPath))
                {
                    AppendLog("ISO save cancelled.");
                    ReportStatus(JobStage.Idle, "Cancelled by user.", 0);
                    return;
                }
                ReportStatus(JobStage.Burning, "Creating ISO image…", 70);
                await DvdBurnService.CreateIsoAsync(
                    authorDir, isoPath, "DVD_VIDEO", burnProg, ct);
            }

            // ── Done ──────────────────────────────────────────────────────
            SetProgress(100);
            ReportStatus(JobStage.Done, "Done! Disc/ISO created successfully.", 100);
            MessageBox.Show("DVD burn completed successfully!", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (OperationCanceledException)
        {
            ReportStatus(JobStage.Cancelled, "Cancelled.", progressBar.Value);
            AppendLog("Job cancelled.");
        }
        catch (Exception ex)
        {
            ReportStatus(JobStage.Failed, $"Error: {ex.Message}", progressBar.Value);
            AppendLog($"ERROR: {ex}");
            MessageBox.Show($"An error occurred:\n{ex.Message}", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetUiBusy(false);
            _cts?.Dispose();
            _cts = null;

            // Clean up temp dir (best-effort)
            try { Directory.Delete(tempDir, recursive: true); } catch { }
        }
    }

    // ── helpers ───────────────────────────────────────────────────────────

    private Task<string> PickIsoSavePathAsync()
    {
        var tcs = new TaskCompletionSource<string>();
        using var dlg = new SaveFileDialog
        {
            Title      = "Save ISO image",
            Filter     = "ISO image (*.iso)|*.iso",
            DefaultExt = "iso",
            FileName   = "dvd_video.iso"
        };
        tcs.SetResult(dlg.ShowDialog() == DialogResult.OK ? dlg.FileName : string.Empty);
        return tcs.Task;
    }

    private void ReportStatus(JobStage stage, string message, int pct)
    {
        lblStatus.Text = $"[{stage}] {message}";
        if (pct >= 0) SetProgress(pct);
    }

    private void SetProgress(int pct)
    {
        progressBar.Value = Math.Clamp(pct, 0, 100);
    }

    /// <summary>
    /// Returns a stable cache path for the transcoded MPEG, keyed by the source
    /// file's identity (full path, size, last-write-time) plus encoding settings.
    /// Any change to those inputs produces a new key, so stale entries are never
    /// reused — just orphaned in the cache dir until manually cleared.
    /// </summary>
    private static string GetCachedMpgPath(
        string inputPath, VideoFormat fmt, AspectRatio aspect, bool fitToDisc)
    {
        var fi = new FileInfo(inputPath);
        string raw = string.Join("|",
            fi.FullName, fi.Length, fi.LastWriteTimeUtc.Ticks, fmt, aspect, fitToDisc);
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        string key = Convert.ToHexString(hash, 0, 8).ToLowerInvariant(); // 16 hex chars

        string cacheDir = Path.Combine(Path.GetTempPath(), "DvdBurner", "cache");
        Directory.CreateDirectory(cacheDir);
        return Path.Combine(cacheDir, $"{key}.mpg");
    }

    private void AppendLog(string line)
    {
        if (InvokeRequired) { Invoke(() => AppendLog(line)); return; }
        txtLog.AppendText(line + Environment.NewLine);
    }

    private void SetUiBusy(bool busy)
    {
        btnStart.Enabled  = !busy && _tools.AllToolsPresent;
        btnCancel.Enabled = busy;
        btnBrowse.Enabled = !busy;
        cboTarget.Enabled = !busy;
        btnRefresh.Enabled = !busy;
        rdoNtsc.Enabled   = !busy;
        rdoPal.Enabled    = !busy;
        cboAspect.Enabled = !busy;
        chkFitDisc.Enabled = !busy;
    }
}
