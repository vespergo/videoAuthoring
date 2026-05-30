using System.Diagnostics;
using System.Text.RegularExpressions;
using DvdBurner.Models;

namespace DvdBurner.Services;

/// <summary>
/// Wraps ffprobe (duration query) and ffmpeg (transcode to DVD-compliant MPEG-2).
/// </summary>
public sealed class FfmpegService
{
    private readonly ToolLocator _tools;

    // matches "time=HH:MM:SS.xx" in ffmpeg stderr progress output
    private static readonly Regex TimeRx =
        new(@"time=(\d+):(\d+):([\d.]+)", RegexOptions.Compiled);

    public FfmpegService(ToolLocator tools) => _tools = tools;

    /// <summary>Returns the duration of <paramref name="inputPath"/> in seconds.</summary>
    public async Task<double> GetDurationSecondsAsync(string inputPath,
        CancellationToken ct = default)
    {
        var psi = new ProcessStartInfo
        {
            FileName               = _tools.FfprobePath,
            Arguments              = $"-v error -show_entries format=duration " +
                                     $"-of csv=p=0 \"{inputPath}\"",
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
            CreateNoWindow         = true
        };

        using var proc = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start ffprobe.");

        string output = await proc.StandardOutput.ReadToEndAsync(ct);
        await proc.WaitForExitAsync(ct);

        if (double.TryParse(output.Trim(),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out double dur))
            return dur;

        throw new InvalidOperationException(
            $"ffprobe returned unexpected output: '{output.Trim()}'");
    }

    /// <summary>
    /// Transcodes <paramref name="inputPath"/> to a DVD-compliant MPEG-2 program stream.
    /// Reports progress as 0–100 (of the transcode stage).
    /// </summary>
    public async Task TranscodeAsync(
        string              inputPath,
        string              outputMpgPath,
        VideoFormat         format,
        AspectRatio         aspect,
        double              totalSeconds,
        bool                fitToDisc,
        IProgress<(int pct, string line)> progress,
        CancellationToken   ct)
    {
        string target = format.ToFfmpegTarget();
        string ar     = aspect.ToAspectString();

        string bitrateArg = string.Empty;
        if (fitToDisc && totalSeconds > 0)
        {
            // DVD-5 usable capacity ~4.37 GiB.  Reserve ~192 kbps for audio.
            const double discBytes  = 4.37 * 1024 * 1024 * 1024;
            const int    audioBps   = 192_000;
            int videoBps = Math.Max(
                1_000_000,
                (int)(discBytes * 8 / totalSeconds) - audioBps);
            // Cap at DVD spec max (9.8 Mbps) to avoid overshooting on short clips
            videoBps = Math.Min(videoBps, 9_800_000);
            bitrateArg = $"-b:v {videoBps} -maxrate {videoBps} -bufsize {videoBps * 2} ";
        }

        string args = $"-y -i \"{inputPath}\" -target {target} -aspect {ar} " +
                      bitrateArg +
                      $"\"{outputMpgPath}\"";

        var psi = new ProcessStartInfo
        {
            FileName               = _tools.FfmpegPath,
            Arguments              = args,
            RedirectStandardError  = true,   // ffmpeg writes progress to stderr
            UseShellExecute        = false,
            CreateNoWindow         = true
        };

        using var proc = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start ffmpeg.");

        ct.Register(() => { try { proc.Kill(entireProcessTree: true); } catch { } });

        string? line;
        while ((line = await proc.StandardError.ReadLineAsync(ct)) is not null)
        {
            progress.Report((-1, line)); // raw line for the log

            var m = TimeRx.Match(line);
            if (m.Success && totalSeconds > 0)
            {
                double elapsed = int.Parse(m.Groups[1].Value) * 3600.0
                               + int.Parse(m.Groups[2].Value) * 60.0
                               + double.Parse(m.Groups[3].Value,
                                     System.Globalization.CultureInfo.InvariantCulture);
                int pct = (int)Math.Clamp(elapsed / totalSeconds * 100, 0, 99);
                progress.Report((pct, line));
            }
        }

        await proc.WaitForExitAsync(ct);

        ct.ThrowIfCancellationRequested();
        if (proc.ExitCode != 0)
            throw new InvalidOperationException($"ffmpeg exited with code {proc.ExitCode}.");
    }
}
