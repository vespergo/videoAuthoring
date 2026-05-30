namespace DvdBurner.Models;

public enum VideoFormat
{
    Ntsc,  // 720x480 29.97 fps
    Pal    // 720x576 25 fps
}

public enum AspectRatio
{
    FourThree,    // 4:3
    SixteenNine   // 16:9
}

public static class VideoFormatExtensions
{
    public static string ToFfmpegTarget(this VideoFormat fmt) => fmt switch
    {
        VideoFormat.Ntsc => "ntsc-dvd",
        VideoFormat.Pal  => "pal-dvd",
        _                => throw new ArgumentOutOfRangeException(nameof(fmt))
    };

    public static string ToAspectString(this AspectRatio ar) => ar switch
    {
        AspectRatio.FourThree   => "4:3",
        AspectRatio.SixteenNine => "16:9",
        _                       => throw new ArgumentOutOfRangeException(nameof(ar))
    };

    public static string ToDvdAuthorEnv(this VideoFormat fmt) => fmt switch
    {
        VideoFormat.Ntsc => "NTSC",
        VideoFormat.Pal  => "PAL",
        _                => throw new ArgumentOutOfRangeException(nameof(fmt))
    };
}
