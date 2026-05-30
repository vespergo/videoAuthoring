# Required tools

Place the following executables (and any required DLLs) directly in this `tools\` folder.

## ffmpeg & ffprobe

Download a Windows GPL build from https://www.gyan.dev/ffmpeg/builds/  
(e.g. `ffmpeg-release-essentials.zip`)

Copy `ffmpeg.exe` and `ffprobe.exe` from the `bin\` subfolder here.

License: LGPL/GPL — see https://ffmpeg.org/legal.html

## dvdauthor

A Windows build is available at https://sourceforge.net/projects/dvdauthor/ or via  
the unofficial Windows port at https://github.com/ldo/dvdauthor (build with MinGW).

Copy `dvdauthor.exe` and all accompanying DLLs here.

License: GPL v2 — see https://dvdauthor.sourceforge.net/

---

The app checks for these files on startup. If any are missing it will display a message
and disable the Start button until they are present.
