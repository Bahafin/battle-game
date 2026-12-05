# Draws the Tactia brand set (concept E, before/after hex): app icon, Android adaptive layers, launch images, title logo. No image model, no downloads.
#   powershell -File tools/art/make_brand_tactia.ps1
param([string]$Logo = "Assets/Game/Resources/Brand/TitleLogo.png", [string]$Out = "Assets/Game/Art/Brand")
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force $Out | Out-Null
$S = 1024
function C($hex, $a = 255) { $c = [System.Drawing.ColorTranslator]::FromHtml($hex); [System.Drawing.Color]::FromArgb($a, $c) }
function Br($hex, $a = 255) { New-Object System.Drawing.SolidBrush (C $hex $a) }
function Grad($x0, $y0, $x1, $y1, $c0, $c1) { New-Object System.Drawing.Drawing2D.LinearGradientBrush((New-Object System.Drawing.PointF $x0, $y0), (New-Object System.Drawing.PointF $x1, $y1), (C $c0), (C $c1)) }
function NewCanvas() {
  $b = New-Object System.Drawing.Bitmap $S, $S
  $g = [System.Drawing.Graphics]::FromImage($b)
  $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
  return @($b, $g)
}
function HexPts($cx, $cy, $r) { $p = @(); for ($k = 0; $k -lt 6; $k++) { $a = [Math]::PI / 180 * (60 * $k - 30); $p += New-Object System.Drawing.PointF ([single]($cx + $r * [Math]::Cos($a))), ([single]($cy + $r * [Math]::Sin($a))) }; return $p }
function Disc($g, $brush, $cx, $cy, $r) { $g.FillEllipse($brush, [single]($cx - $r), [single]($cy - $r), [single](2 * $r), [single](2 * $r)) }
function Ring($g, $pen, $cx, $cy, $r) { $g.DrawEllipse($pen, [single]($cx - $r), [single]($cy - $r), [single](2 * $r), [single](2 * $r)) }
function PenOf($hex, $w) { $p = New-Object System.Drawing.Pen (C $hex), $w; $p.LineJoin = 'Round'; return $p }
function Pt($x, $y) { New-Object System.Drawing.PointF ([single]$x), ([single]$y) }



function Bg($g, $w, $h) { $g.FillRectangle((New-Object System.Drawing.Drawing2D.LinearGradientBrush((New-Object System.Drawing.Point 0, 0), (New-Object System.Drawing.Point $w, $h), (C '#1f2f4a'), (C '#0c1626'))), 0, 0, $w, $h) }
# The emblem in a 1024 design space (bounds about x 170-860, y 150-880).
function Emblem($g) {
  $ghost = HexPts 430 450 300
  $g.FillPolygon((Br '#e6d4a9' 40), $ghost)
  $dp = PenOf '#e6d4a9' 14; $dp.DashStyle = 'Dash'; $g.DrawPolygon($dp, $ghost)
  $front = HexPts 600 580 300
  $g.FillPolygon((Br '#000000' 90), (HexPts 610 596 300))
  $g.FillPolygon((Grad 300 300 900 880 '#f0cf7a' '#b07a2c'), $front); $g.DrawPolygon((PenOf '#2c1a0c' 16), $front)
  $g.DrawPolygon((PenOf '#2c1a0c' 6), (HexPts 600 580 215))
  $pp = PenOf '#a63a2e' 26; $pp.StartCap = 'Round'; $pp.EndCap = 'Round'
  $g.DrawBezier($pp, (Pt 470 700), (Pt 520 520), (Pt 620 640), (Pt 730 470))
  Disc $g (Br '#2c1a0c') 470 700 26; Disc $g (Br '#a63a2e') 730 470 30; Ring $g (PenOf '#2c1a0c' 8) 730 470 30
  $gp = PenOf '#e6d4a9' 12; $gp.DashStyle = 'Dash'; $gp.StartCap = 'Round'
  $g.DrawBezier($gp, (Pt 330 540), (Pt 360 380), (Pt 440 420), (Pt 520 300))
}
function Canvas2($w, $h, $pf = 'Format32bppArgb') { $b = New-Object System.Drawing.Bitmap $w, $h, ([System.Drawing.Imaging.PixelFormat]$pf); $g = [System.Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; return @($b, $g) }
# place the emblem so its bounds (515,515 centre, ~730 wide) cover $frac of $dim, centred in w x h
function Place($g, $w, $h, $frac, $dim) { $k = $frac * $dim / 730.0; $g.TranslateTransform([single]($w / 2), [single]($h / 2)); $g.ScaleTransform([single]$k, [single]$k); $g.TranslateTransform(-515, -515) }

# App icon 1024, no alpha
$b, $g = Canvas2 1024 1024 'Format24bppRgb'; Bg $g 1024 1024; Place $g 1024 1024 0.80 1024; Emblem $g; $g.Dispose(); $b.Save("$Out\AppIcon-1024.png"); $b.Dispose()
# Title logo
$b, $g = Canvas2 320 320 'Format24bppRgb'; Bg $g 320 320; Place $g 320 320 0.80 320; Emblem $g; $g.Dispose(); New-Item -ItemType Directory -Force (Split-Path $Logo) | Out-Null; $b.Save($Logo); $b.Dispose()
# Android adaptive layers (432; the safe zone is the middle 66%)
$b, $g = Canvas2 432 432 'Format24bppRgb'; Bg $g 432 432; $g.Dispose(); $b.Save("$Out\Android-adaptive-background-432.png"); $b.Dispose()
$b, $g = Canvas2 432 432; Place $g 432 432 0.58 432; Emblem $g; $g.Dispose(); $b.Save("$Out\Android-adaptive-foreground-432.png"); $b.Dispose()
# Launch images (full bleed navy, emblem about 36% of the short side)
foreach ($d in @(@(1600, 1200, 'Launch-landscape-1600x1200.png'), @(1200, 1600, 'Launch-portrait-1200x1600.png'))) {
  $b, $g = Canvas2 $d[0] $d[1] 'Format24bppRgb'; Bg $g $d[0] $d[1]; Place $g $d[0] $d[1] 0.36 ([Math]::Min($d[0], $d[1])); Emblem $g; $g.Dispose(); $b.Save("$Out\$($d[2])"); $b.Dispose()
}
Write-Output "done"
