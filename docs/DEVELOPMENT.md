# Development

The game is one shared C# project with two front ends: Unity, and a standalone Windows, Linux and macOS player that runs the same game and view code through raylib.

## Run it

- **Windows x64** — Run [Play/MoonBucket.exe](../Play/MoonBucket.exe) with [raylib.dll](../Play/raylib.dll) and the complete [Data folder](../Play/Data) beside it. You can also unzip the Windows download and launch the executable inside. Choose **Learn to play** for the guided night, **Single Player** to start, or **Settings** to change the controls and display. Press M to toggle sound for the current window. The standalone player runs the Unity project's shared C# game and view code through raylib.
- **Linux x64** — Extract [MoonBucket-Linux.tar.gz](../MoonBucket-Linux.tar.gz) and run `MoonBucket/MoonBucket`. It needs OpenGL 3.3, glibc 2.29 or later and X11, or XWayland on a Wayland desktop. There is nothing else to install.
- **macOS, Apple silicon** — Extract [MoonBucket-Mac.zip](../MoonBucket-Mac.zip) and open `MoonBucket.app`. It needs macOS 14 or later. The first time, allow it under **System Settings → Privacy & Security → Open Anyway**.
- **Unity** — Open [MoonBucket](../MoonBucket) in a licensed Unity 6000.7.0f1 Editor. Open [Clearing.unity](../MoonBucket/Assets/Clearing.unity) and press Play. The scene starts empty and [MoonGame.cs](../MoonBucket/Assets/MoonGame.cs) creates the game at runtime. Use **Moon → Build Windows** for the Unity player. Editor startup was blocked here by a missing license.

Run `BuildPlayer.cmd` from the repository root to rebuild the Windows player, and `Verify.cmd` to run the checks.

## Networking

The network code sits behind two small interfaces in [Wire.cs](../MoonBucket/Assets/Game/Wire.cs), so another transport can be added beside TCP.

## Package the Windows download

Run `Package.cmd` from the repository root. It rebuilds the player, stops if a file is missing, empty or out of date, runs the packed copy, then replaces [MoonBucket-Windows.zip](../MoonBucket-Windows.zip). A failure leaves the old zip in place.

- **Version** - Change it in [Tools/Launcher.cs](../Tools/Launcher.cs) and `bundleVersion` in the Unity project settings. Packaging stops if they differ.
- **Icon** - After changing [assets/icon.svg](../assets/icon.svg), run `powershell -ExecutionPolicy Bypass -File Tools\MakeIcon.ps1`, then `Package.cmd`. It needs Microsoft Edge and writes the Windows and Mac player icons and the Unity project icon. Run `PackageMac.cmd` too.
- **Crash log** - The player saves crashes to `%LOCALAPPDATA%\MoonBucket\crash.log` and shows the player where.
- **Signing** - The executable is not signed, so Windows SmartScreen may warn people who download it.

## Package the Linux download

On Windows, start Docker Desktop and run `PackageLinux.cmd`. On Linux, run `./BuildLinux.sh` with the .NET 10 SDK installed, plus `xvfb` if there is no display. Either one builds the player, stops if an asset is missing, runs the packed copy, then replaces [MoonBucket-Linux.tar.gz](../MoonBucket-Linux.tar.gz). Add `check` to run the test suite on Linux instead. In a container that takes several minutes, because everything is drawn without a graphics card.

- **Code** - It is the same C#, compiled for .NET 10 by [Tools/MoonBucket.csproj](../Tools/MoonBucket.csproj) with `LINUX` defined. .NET is packed inside the executable. `libraylib.so` is from the official raylib 5.5 release.
- **Files** - Saves and settings live in `~/.config/MoonBucket`, the crash log in `~/.local/share/MoonBucket/crash.log`.
- **Crash log** - A fault inside raylib or the graphics driver ends the game without a crash log on Linux. Errors in the game itself, missing files and a window that cannot open are logged.

## Package the macOS download

On Windows, start Docker Desktop and run `PackageMac.cmd`. On a Mac, run `./BuildMac.sh` with the .NET 10 SDK installed. Either one builds and signs the app, stops if an asset is missing, then replaces [MoonBucket-Mac.zip](../MoonBucket-Mac.zip). Only a Mac can run the packed copy first, or run the test suite with `./BuildMac.sh check`.

- **Testing without a Mac** - [The macOS workflow](../.github/workflows/mac.yml) runs on GitHub's Macs for pull requests that touch the game. It runs the checked-in zip, builds a fresh one, runs the test suite, and keeps the zip and review screenshots as an artifact.
- **Code** - It is the same C#, compiled for .NET 10 by [Tools/MoonBucket.csproj](../Tools/MoonBucket.csproj) with `MACOS` defined. `libraylib.dylib` is from the official raylib 5.5 release.
- **Signing** - The app has an ad-hoc signature, which Apple silicon requires but which names no developer. Opening it without a warning needs a paid Apple Developer ID and notarization.
- **Intel Macs** - Not supported. raylib already covers them, but .NET needs a separate `osx-x64` build.
- **Files** - Saves, settings and the crash log live in `~/Library/Application Support/MoonBucket`.

## Measure a wave

Run `WaveLab.cmd --open` to simulate every wave across accuracies, crews and upgrades, and see expected damage and time. It also tests waves you write yourself. See [Tools/WaveLab](../Tools/WaveLab/README.md).

## Trailer

The 80-second trailer runs live in the game's own engine, scored and cut to the beat. Run `TRAILER.cmd` to play it. **Space** pauses, **left and right arrows** jump between shots, **F** toggles the window and **Esc** leaves.

`TRAILER.cmd record` prints the 3840x2160, 60 fps master with sound to `trailer/trailer.mp4`, and `TRAILER.cmd draft` prints a small quick copy. Recording needs Python with `imageio-ffmpeg`. Every frame is a function of its number, so slow machines print the same film. See [Art/Trailer.md](../Art/Trailer.md) for the direction and shot list.

## Art and sound

The clearing and mine use a library of articulated Blender mesh parts. Mesh pivots, vertex pigments and light tags feed both renderers. The camera, character poses, attack curves, lift, winch, sling, moonrise, particles and sound cues run in the shared C# view. The menu shows a live scene with both witches. The map shows your location, partner and seed.

See [Art/README.md](../Art/README.md) for source and rebuild notes. The [credits](../Play/CREDITS.txt) list the music, effects, adaptations and licenses. Keep those credits, the [Alegreya font license](../Play/ALEGREYA-LICENSE.txt) and [raylib license](../Play/RAYLIB-LICENSE.txt) with the player.

The [Blender library](../Art/Underbough.blend) holds the editable art. [Playtest results and verification](../TESTS.md) list the paired runs and the outstanding checks.
