# Rebuilds the Windows player and packs MoonBucket-Windows.zip. Run Package.cmd.
# The old zip is replaced only after the new one has been unpacked and run.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$work = Join-Path ([IO.Path]::GetTempPath()) ('moon-package-' + [guid]::NewGuid())
try {
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    & "$root\BuildPlayer.cmd"
    if ($LASTEXITCODE) { throw 'The player did not build. Close the game if it is running.' }

    # Everything the zip must hold. Unity keeps a .meta beside each asset, so a
    # .meta on its own means the asset was lost.
    $files = @('MoonBucket.exe', 'raylib.dll', 'START.txt', 'CREDITS.txt', 'ALEGREYA-LICENSE.txt', 'RAYLIB-LICENSE.txt')
    $grove = "$root\MoonBucket\Assets\Resources\Grove"
    $assets = @(Get-ChildItem $grove -File | ForEach-Object { $_.Name -replace '\.meta$', '' } | Sort-Object -Unique)
    if (-not $assets) { throw "No runtime assets in $grove" }
    $files += $assets | ForEach-Object { "Data/$_" }

    $problems = @(foreach ($file in $files) {
        $item = Get-Item "$root\Play\$file" -ErrorAction SilentlyContinue
        if (-not $item) { "missing: Play/$file" }
        elseif ($item.Length -eq 0) { "empty: Play/$file" }
    })
    $problems += @(foreach ($name in $assets) {
        if (-not (Test-Path "$grove\$name")) { "missing: Resources/Grove/$name" }
        elseif ((Test-Path "$root\Play\Data\$name") -and
            (Get-FileHash "$grove\$name").Hash -ne (Get-FileHash "$root\Play\Data\$name").Hash) { "out of date: Play/Data/$name" }
    })
    $problems += @(Get-ChildItem "$root\Play\Data" -File | Where-Object { $assets -notcontains $_.Name } |
        ForEach-Object { "not a game asset, delete it: Play/Data/$($_.Name)" })
    $version = (Get-Item "$root\Play\MoonBucket.exe").VersionInfo.ProductVersion
    $unity = [regex]::Match([IO.File]::ReadAllText("$root\MoonBucket\ProjectSettings\ProjectSettings.asset"), 'bundleVersion: *(\S+)').Groups[1].Value
    if ($version -ne $unity) { $problems += "version $version in Tools/Launcher.cs, but $unity in the Unity project" }
    if ($problems) { throw "Cannot package:`n  " + ($problems -join "`n  ") }

    New-Item -ItemType Directory $work | Out-Null
    $zip = [IO.Compression.ZipFile]::Open("$work\new.zip", 'Create')
    try {
        foreach ($file in $files) {
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, "$root\Play\$file", "MoonBucket/$file", 'Optimal')
        }
    } finally { $zip.Dispose() }

    # Run the copy a player would get, away from the repository.
    [IO.Compression.ZipFile]::ExtractToDirectory("$work\new.zip", "$work\player")
    $run = Start-Process "$work\player\MoonBucket\MoonBucket.exe" '--smoke' -WorkingDirectory $work -PassThru
    $null = $run.Handle   # Keeps ExitCode readable after the process ends.
    if (-not $run.WaitForExit(120000)) { $run.Kill(); $run.WaitForExit(); throw 'The packaged game did not finish its smoke run.' }
    if ($run.ExitCode) { throw "The packaged game failed its smoke run. See $env:LOCALAPPDATA\MoonBucket\crash.log" }

    Copy-Item "$work\new.zip" "$root\MoonBucket-Windows.zip" -Force
    $size = (Get-Item "$root\MoonBucket-Windows.zip").Length / 1MB
    "PASS packaged version $version, $($files.Count) files, $($size.ToString('0.0')) MB"
    if ((Get-AuthenticodeSignature "$root\Play\MoonBucket.exe").Status -ne 'Valid') {
        'NOTE MoonBucket.exe is not signed, so Windows SmartScreen may warn players.'
    }
} catch {
    Write-Host "FAIL $($_.Exception.Message)"
    exit 1
} finally { Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue }
