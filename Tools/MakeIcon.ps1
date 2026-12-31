# Renders assets/icon.svg to Tools/MoonBucket.ico, Tools/Mac/MoonBucket.icns, and to the Unity project's
# MoonBucket/Assets/Icon.png, with Microsoft Edge.
# Run after changing the SVG, then run BuildPlayer.cmd and PackageMac.cmd.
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
    $rendered = foreach ($size in 16, 20, 24, 32, 40, 48, 64, 128, 256, 512, 1024) {
        # Edge enforces a minimum window size, so draw in the corner and crop.
        $html = "<!doctype html><style>*{margin:0}svg{display:block;width:${size}px;height:${size}px}</style>$svg"
        [IO.File]::WriteAllText("$work\$size.html", $html)
        $uri = ([uri]"$work\$size.html").AbsoluteUri
        $run = Start-Process $edge -PassThru -Wait -WindowStyle Hidden -ArgumentList @('--headless', '--disable-gpu',
            '--force-device-scale-factor=1', '--hide-scrollbars', '--default-background-color=00000000', '--window-size=1100,1200',
            "`"--user-data-dir=$work\profile`"", "`"--screenshot=$work\$size.png`"", $uri)
        if (-not (Test-Path "$work\$size.png")) { throw "Edge did not render the $size px icon (exit $($run.ExitCode))." }
        $page = New-Object Drawing.Bitmap "$work\$size.png"
        $crop = $page.Clone((New-Object Drawing.Rectangle 0, 0, $size, $size), [Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $png = New-Object IO.MemoryStream
        $crop.Save($png, [Drawing.Imaging.ImageFormat]::Png)
        $page.Dispose(); $crop.Dispose()
        [pscustomobject]@{ Size = $size; Bytes = $png.ToArray() }
    }
    $images = @($rendered | Where-Object { $_.Size -le 256 })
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

    # Each .icns entry is a type, a big-endian length that counts its own 8-byte header, and a PNG.
    function ConvertTo-BigEndian([int]$n) { $b = [BitConverter]::GetBytes($n); [Array]::Reverse($b); , $b }
    $types = [ordered]@{ ic11 = 32; ic12 = 64; ic07 = 128; ic08 = 256; ic09 = 512; ic10 = 1024 }
    $body = New-Object IO.MemoryStream
    $w = New-Object IO.BinaryWriter $body
    foreach ($type in $types.Keys) {
        [byte[]]$png = ($rendered | Where-Object { $_.Size -eq $types[$type] }).Bytes
        $w.Write([Text.Encoding]::ASCII.GetBytes($type)); $w.Write([byte[]](ConvertTo-BigEndian ($png.Length + 8))); $w.Write($png)
    }
    [byte[]]$icns = [Text.Encoding]::ASCII.GetBytes('icns') + (ConvertTo-BigEndian ($body.Length + 8)) + $body.ToArray()
    [IO.File]::WriteAllBytes("$PSScriptRoot\Mac\MoonBucket.icns", $icns)
    "PASS icon, $($rendered.Count) sizes"
} finally { Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue }
