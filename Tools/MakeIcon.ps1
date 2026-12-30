# Renders assets/icon.svg to Tools/MoonBucket.ico, and to the Unity project's
# MoonBucket/Assets/Icon.png, with Microsoft Edge.
# Run after changing the SVG, then run BuildPlayer.cmd.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$edge = @("${env:ProgramFiles(x86)}", $env:ProgramFiles) | ForEach-Object { "$_\Microsoft\Edge\Application\msedge.exe" } |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Microsoft Edge is needed to render the icon.' }
$work = Join-Path ([IO.Path]::GetTempPath()) ('moon-icon-' + [guid]::NewGuid())
New-Item -ItemType Directory $work | Out-Null
try {
    Add-Type -AssemblyName System.Drawing
    $svg = [IO.File]::ReadAllText("$root\assets\icon.svg")
    $images = foreach ($size in 16, 20, 24, 32, 40, 48, 64, 128, 256) {
        # Edge enforces a minimum window size, so draw in the corner and crop.
        $html = "<!doctype html><style>*{margin:0}svg{display:block;width:${size}px;height:${size}px}</style>$svg"
        [IO.File]::WriteAllText("$work\$size.html", $html)
        $uri = ([uri]"$work\$size.html").AbsoluteUri
        $run = Start-Process $edge -PassThru -Wait -WindowStyle Hidden -ArgumentList @('--headless', '--disable-gpu',
            '--force-device-scale-factor=1', '--hide-scrollbars', '--default-background-color=00000000', '--window-size=600,600',
            "`"--user-data-dir=$work\profile`"", "`"--screenshot=$work\$size.png`"", $uri)
        if (-not (Test-Path "$work\$size.png")) { throw "Edge did not render the $size px icon (exit $($run.ExitCode))." }
        $page = New-Object Drawing.Bitmap "$work\$size.png"
        $crop = $page.Clone((New-Object Drawing.Rectangle 0, 0, $size, $size), [Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $png = New-Object IO.MemoryStream
        $crop.Save($png, [Drawing.Imaging.ImageFormat]::Png)
        $page.Dispose(); $crop.Dispose()
        [pscustomobject]@{ Size = $size; Bytes = $png.ToArray() }
    }
    $out = New-Object IO.MemoryStream
    $w = New-Object IO.BinaryWriter $out
    $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$images.Count)
    $offset = 6 + 16 * $images.Count
    foreach ($i in $images) {
        $side = [byte]($i.Size % 256)
        $w.Write($side); $w.Write($side); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32)
        $w.Write([uint32]$i.Bytes.Length); $w.Write([uint32]$offset)
        $offset += $i.Bytes.Length
    }
    foreach ($i in $images) { $w.Write([byte[]]$i.Bytes) }
    [IO.File]::WriteAllBytes("$PSScriptRoot\MoonBucket.ico", $out.ToArray())
    [IO.File]::WriteAllBytes("$root\MoonBucket\Assets\Icon.png", [byte[]]$images[-1].Bytes)
    "PASS icon, $($images.Count) sizes"
} finally { Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue }
