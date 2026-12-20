Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot 'app.ico'
$root = Split-Path $PSScriptRoot -Parent
$docsDir = Join-Path $root 'docs'
New-Item -ItemType Directory -Force $docsDir | Out-Null
$logoOut = Join-Path $docsDir 'logo.png'

function New-RoundPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$rad) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [Math]::Min($rad * 2.0, [Math]::Min($w, $h))
    if ($d -le 0.5) {
        $p.AddRectangle((New-Object System.Drawing.RectangleF $x, $y, $w, $h))
        return $p
    }
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$pngs = @()
foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)
    $k = $s / 256.0
    $r = New-Object System.Drawing.RectangleF (8 * $k), (8 * $k), (240 * $k), (240 * $k)
    $bgPath = New-RoundPath (8 * $k) (8 * $k) (240 * $k) (240 * $k) (56 * $k)
    $c1 = [System.Drawing.Color]::FromArgb(59, 110, 255)
    $c2 = [System.Drawing.Color]::FromArgb(150, 80, 250)
    $br = New-Object System.Drawing.Drawing2D.LinearGradientBrush $r, $c1, $c2, 45.0
    $g.FillPath($br, $bgPath)

    # Crisp centered geometric "T"
    $topBar = New-RoundPath (58 * $k) (58 * $k) (140 * $k) (36 * $k) (10 * $k)
    $stem = New-RoundPath (109 * $k) (58 * $k) (38 * $k) (142 * $k) (10 * $k)
    $g.FillPath([System.Drawing.Brushes]::White, $topBar)
    $g.FillPath([System.Drawing.Brushes]::White, $stem)

    $topBar.Dispose(); $stem.Dispose(); $bgPath.Dispose(); $br.Dispose()
    $g.Dispose()

    if ($s -eq 256) {
        $bmp.Save($logoOut, [System.Drawing.Imaging.ImageFormat]::Png)
    }

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += , $ms.ToArray()
    $ms.Dispose()
    $bmp.Dispose()
}

$fs = [System.IO.File]::Create($out)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $b = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([byte]$b); $bw.Write([byte]$b); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([UInt16]1); $bw.Write([UInt16]32)
    $bw.Write([UInt32]$pngs[$i].Length); $bw.Write([UInt32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($d in $pngs) { $bw.Write($d) }
$bw.Close()
Write-Output "Icon written: $out"
Write-Output "Logo written: $logoOut"
