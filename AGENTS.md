# Agent instructions

## Keep the Windows player current

When you change game code, the standalone renderer, or runtime assets, rebuild `Play/MoonBucket.exe` before finishing. The repository's Unity C# sources are shared with that player, so a source edit can leave the checked-in executable stale even when the Unity project itself compiles.

Run `BuildPlayer.cmd` from the repository root. It copies the current Grove runtime assets into `Play/Data` and compiles the standalone Windows player without running the test suite. If the build fails, report that clearly and do not claim the executable is updated. When the user asks for a refreshed downloadable release, run `Package.cmd`. It rebuilds the player, checks every file, runs the packed copy and only then replaces `MoonBucket-Windows.zip`. Never edit the zip by hand.

The Linux download, `MoonBucket-Linux.tar.gz`, shares the same sources. When the user asks for a refreshed downloadable release, also run `PackageLinux.cmd` (needs Docker Desktop running). Never edit the archive by hand. Code for one system goes behind `#if LINUX` or `#if MACOS` in `Tools/`. Files in `MoonBucket/Assets` are also compiled by Unity, so check the system at run time there.

The Mac download, `MoonBucket-Mac.zip`, works the same way: also run `PackageMac.cmd` (needs Docker Desktop) for a refreshed release. It cannot run the app, so the macOS workflow on GitHub has to pass before you say the Mac build works.
