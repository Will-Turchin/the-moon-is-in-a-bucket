# Agent instructions

## Keep the Windows player current

When you change game code, the standalone renderer, or runtime assets, rebuild `Play/MoonBucket.exe` before finishing. The repository's Unity C# sources are shared with that player, so a source edit can leave the checked-in executable stale even when the Unity project itself compiles.

Run `BuildPlayer.cmd` from the repository root. It copies the current Grove runtime assets into `Play/Data` and compiles the standalone Windows player without running the test suite. If the build fails, report that clearly and do not claim the executable is updated. Update `MoonBucket-Windows.zip` too when the user asks for a refreshed downloadable release.
