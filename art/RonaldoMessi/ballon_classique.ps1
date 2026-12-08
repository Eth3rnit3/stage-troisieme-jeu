# Ballon blanc et noir classique pour la scène Round (Windows PowerShell 5.1, System.Drawing).
# Sortie : game/Assets/Game/Art/RonaldoMessi/BallonClassique.png, 160 × 160, diamètre visible 144 px (0,7 unité à 206 px/unité dans Unity).
# Relancer depuis la racine du dépôt :  powershell -NoProfile -File art/RonaldoMessi/ballon_classique.ps1

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$artDir = Join-Path $root 'game/Assets/Game/Art/RonaldoMessi'
New-Item -ItemType Directory -Force $artDir | Out-Null

$size = 160
$radius = 72.0
$ball = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($ball)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$c = $size / 2.0
$circle = New-Object System.Drawing.Drawing2D.GraphicsPath
$circle.AddEllipse([float]($c - $radius), [float]($c - $radius), [float](2 * $radius), [float](2 * $radius))
$shade = New-Object System.Drawing.Drawing2D.PathGradientBrush($circle)
$shade.CenterPoint = New-Object System.Drawing.PointF([float]($c - 22), [float]($c - 24))
$shade.CenterColor = [System.Drawing.Color]::White
$shade.SurroundColors = @([System.Drawing.Color]::FromArgb(255, 176, 184, 196))
$g.FillPath($shade, $circle)
$g.SetClip($circle)

function Pentagon([float]$px, [float]$py, [float]$r, [float]$rotation) {
    $pts = for ($k = 0; $k -lt 5; $k++) {
        $a = ($rotation + $k * 72 - 90) * [Math]::PI / 180
        New-Object System.Drawing.PointF(($px + $r * [Math]::Cos($a)), ($py + $r * [Math]::Sin($a)))
    }
    return , $pts
}
$black = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 22, 24, 30))
$seam = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 60, 64, 72), 2.2)
$center = Pentagon $c $c 21 0
$outers = @()
for ($k = 0; $k -lt 5; $k++) {
    $a = ($k * 72 - 90) * [Math]::PI / 180
    # Pentagone extérieur dans l'axe d'un sommet du pentagone central, un sommet tourné vers le centre.
    $outers += , (Pentagon ($c + 68 * [Math]::Cos($a)) ($c + 68 * [Math]::Sin($a)) 21 ($k * 72 + 180))
}
for ($k = 0; $k -lt 5; $k++) {
    $outer = $outers[$k]
    $next = $outers[($k + 1) % 5]
    # Coutures des hexagones blancs : sommet central -> pentagone extérieur, puis entre pentagones voisins.
    $g.DrawLine($seam, $center[$k], $outer[0])
    $best = $null; $bestDistance = 1e9
    foreach ($i in 1, 4) { foreach ($j in 1, 4) {
        $d = [Math]::Pow($outer[$i].X - $next[$j].X, 2) + [Math]::Pow($outer[$i].Y - $next[$j].Y, 2)
        if ($d -lt $bestDistance) { $bestDistance = $d; $best = @($outer[$i], $next[$j]) }
    } }
    $g.DrawLine($seam, $best[0], $best[1])
}
foreach ($outer in $outers) { $g.FillPolygon($black, $outer) }
$g.FillPolygon($black, $center)
$g.ResetClip()
$rim = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 30, 34, 42), 3)
$g.DrawEllipse($rim, [float]($c - $radius), [float]($c - $radius), [float](2 * $radius), [float](2 * $radius))
$g.Dispose()
$ball.Save((Join-Path $artDir 'BallonClassique.png'), [System.Drawing.Imaging.ImageFormat]::Png)
$ball.Dispose()
"Export : BallonClassique.png"
