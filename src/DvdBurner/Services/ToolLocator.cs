namespace DvdBurner.Services;

/// <summary>
/// Resolves bundled external tool paths relative to the app's base directory.
/// </summary>
public sealed class ToolLocator
{
    private readonly string _toolsDir;

    public ToolLocator()
    {
        _toolsDir = Path.Combine(AppContext.BaseDirectory, "tools");
    }

    public string FfmpegPath   => Path.Combine(_toolsDir, "ffmpeg.exe");
    public string FfprobePath  => Path.Combine(_toolsDir, "ffprobe.exe");
    public string DvdAuthorPath => Path.Combine(_toolsDir, "dvdauthor.exe");

    /// <summary>
    /// Returns null when all tools are present; otherwise a human-readable message
    /// listing what's missing.
    /// </summary>
    public string? GetMissingToolsMessage()
    {
        var missing = new List<string>();
        if (!File.Exists(FfmpegPath))    missing.Add("ffmpeg.exe");
        if (!File.Exists(FfprobePath))   missing.Add("ffprobe.exe");
        if (!File.Exists(DvdAuthorPath)) missing.Add("dvdauthor.exe");

        if (missing.Count == 0) return null;

        return $"Missing tools in '{_toolsDir}':\n  {string.Join("\n  ", missing)}\n\n" +
               "See tools\\README.md for download instructions.";
    }

    public bool AllToolsPresent => GetMissingToolsMessage() is null;
}
