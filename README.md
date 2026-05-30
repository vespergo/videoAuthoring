# DVD Burner

A Windows WinForms application (.NET 8) that takes an `.avi` file and produces a
**playable DVD-Video** disc (or `.iso` image) that works in set-top DVD players.

## Pipeline

```
AVI input
  → ffmpeg transcode  →  DVD-compliant MPEG-2 program stream
  → dvdauthor         →  VIDEO_TS / AUDIO_TS folder structure
  → IMAPI2 (Windows)  →  Physical DVD-R/RW  or  .iso image file
```

## Setup

1. **Build** (requires .NET 8 SDK and Windows):
   ```
   dotnet build DvdBurner.sln -c Release
   ```

2. **Add external tools** — see [`tools\README.md`](tools/README.md) for where to
   download `ffmpeg.exe`, `ffprobe.exe`, and `dvdauthor.exe`, then copy them into
   the `tools\` folder (next to the `.exe`).

3. **Run** `src\DvdBurner\bin\Release\net8.0-windows\DvdBurner.exe`  
   (elevated — the app requests Administrator via its manifest, required by IMAPI2).

## Usage

| Control | Purpose |
|---|---|
| **Browse…** | Pick the input `.avi` file |
| **TV format** | NTSC (North America/Japan) or PAL (Europe/Australia) |
| **Aspect ratio** | 4:3 standard or 16:9 widescreen |
| **Fit to DVD-5** | Automatically calculates video bitrate to fit a 4.7 GB disc |
| **Destination** | Physical DVD recorder or "Create ISO image…" (test without a disc) |
| **Refresh** | Re-scan for DVD recorders after inserting a drive |

Click **Start** — progress and ffmpeg/dvdauthor output appear in the log area.
**Cancel** stops the job and kills any running child process.

## Testing without a disc or burner

Select **"Create ISO image…"** as the destination. The full transcode → author
pipeline runs and the result is an `.iso` file you can mount in Windows or open
in VLC (`Media → Open Disc → Browse` to the ISO).

## License notes

- `ffmpeg` / `ffprobe`: LGPL/GPL — https://ffmpeg.org/legal.html  
- `dvdauthor`: GPL v2 — https://dvdauthor.sourceforge.net/  
- This application itself: MIT / your license here
