# Draws three text-free app icon concepts (1024x1024 PNG) and a contact sheet with GDI+. No image model, no downloads.
#   powershell -File tools/art/make_icon_concepts.ps1 [-Out docs/design/icon-concepts]
param([string]$Out = "docs/design/icon-concepts")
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

# ---------- A: hoplite shield with a strategy hex
$b, $g = NewCanvas
$g.FillRectangle((Grad 0 0 0 $S '#3a2616' '#1c120a'), 0, 0, $S, $S)
Disc $g (Br '#000000' 90) 512 548 410
Disc $g (Grad 150 100 880 940 '#e0b25a' '#8a5a1c') 512 512 410
Disc $g (Grad 150 100 880 940 '#b07a2c' '#5e3a10') 512 512 372
Ring $g (PenOf '#f0d28a' 8) 512 512 392
Ring $g (PenOf '#2c1a0c' 10) 512 512 340
Disc $g (Br '#8e2a22') 512 512 330
Disc $g (Br '#a63a2e') 512 500 300
$hx = HexPts 512 512 215
$g.FillPolygon((Br '#e6d3a8'), $hx); $g.DrawPolygon((PenOf '#2c1a0c' 14), $hx)
$h2 = HexPts 512 512 150; $g.DrawPolygon((PenOf '#2c1a0c' 5), $h2)
Disc $g (Br '#c9962f') 440 480 62; Ring $g (PenOf '#2c1a0c' 8) 440 480 62
Disc $g (Br '#a63a2e') 590 560 62; Ring $g (PenOf '#2c1a0c' 8) 590 560 62
$g.DrawLine((PenOf '#2c1a0c' 12), 440, 480, 590, 560)
$g.Dispose(); $b.Save("$Out\concept-a-shield-hex.png"); $b.Dispose()

# ---------- B: plumed hoplite helmet, front view
$b, $g = NewCanvas
$g.FillRectangle((Grad 0 0 0 $S '#25404f' '#10202a'), 0, 0, $S, $S)
Disc $g (Br '#f0d28a' 28) 512 520 440
# plume
$pl = New-Object System.Drawing.Drawing2D.GraphicsPath
$pl.AddBezier((Pt 270 400), (Pt 280 40), (Pt 744 40), (Pt 754 400))
$pl.AddBezier((Pt 754 400), (Pt 700 200), (Pt 324 200), (Pt 270 400))
$g.FillPath((Grad 0 60 0 400 '#d8493a' '#7e1c16'), $pl)
for ($i = 0; $i -lt 9; $i++) { $x = 330 + $i * 45; $g.DrawLine((PenOf '#5a1410' 6), [single]$x, [single](340 - [Math]::Abs($i - 4) * 18 - 140), [single]$x, [single](340 - [Math]::Abs($i - 4) * 18 - 10)) }
# helmet
$hm = New-Object System.Drawing.Drawing2D.GraphicsPath
$hm.AddBezier((Pt 252 520), (Pt 232 250), (Pt 792 250), (Pt 772 520))
$hm.AddLine((Pt 772 520), (Pt 772 650))
$hm.AddBezier((Pt 772 650), (Pt 772 790), (Pt 660 870), (Pt 604 920))
$hm.AddLine((Pt 604 920), (Pt 560 920)); $hm.AddLine((Pt 560 920), (Pt 560 690)); $hm.AddLine((Pt 560 690), (Pt 464 690)); $hm.AddLine((Pt 464 690), (Pt 464 920))
$hm.AddLine((Pt 464 920), (Pt 420 920))
$hm.AddBezier((Pt 420 920), (Pt 364 870), (Pt 252 790), (Pt 252 650))
$hm.CloseFigure()
$m = New-Object System.Drawing.Drawing2D.Matrix; $m.Translate(0, 14); $sh = $hm.Clone(); $sh.Transform($m)
$g.FillPath((Br '#000000' 90), $sh)
$g.FillPath((Grad 252 250 772 920 '#e8bd64' '#8a5a1c'), $hm)
$g.DrawPath((PenOf '#2c1a0c' 12), $hm)
# eye openings either side of the nose guard, and a brow line
$g.FillPolygon((Br '#1c120a'), @((Pt 318 560), (Pt 470 575), (Pt 462 668), (Pt 336 650)))
$g.FillPolygon((Br '#1c120a'), @((Pt 706 560), (Pt 554 575), (Pt 562 668), (Pt 688 650)))
$g.DrawBezier((PenOf '#2c1a0c' 10), (Pt 290 500), (Pt 420 460), (Pt 604 460), (Pt 734 500))
$g.DrawBezier((PenOf '#fff2c0' 8), (Pt 330 420), (Pt 380 340), (Pt 440 320), (Pt 500 316))
$g.Dispose(); $b.Save("$Out\concept-b-plumed-helmet.png"); $b.Dispose()

# ---------- C: laurel wreath around a gold hex
$b, $g = NewCanvas
$g.FillRectangle((Grad 0 0 $S $S '#7e2a22' '#3c120e'), 0, 0, $S, $S)
$cx = 512; $cy = 520
foreach ($side in @([int]-1, [int]1)) {
  for ($i = 0; $i -lt 12; $i++) {
    $th = [Math]::PI / 180 * (8 + $i * 13.5)                  # angle from the bottom, going up each side
    $px = $cx + $side * 335 * [Math]::Sin($th)
    $py = $cy + 335 * [Math]::Cos($th)
    $tang = [Math]::Atan2(-[Math]::Sin($th), $side * [Math]::Cos($th)) * 180 / [Math]::PI
    foreach ($o in @([int]-1, [int]1)) {
      $gst = $g.Save()
      $g.TranslateTransform([single]$px, [single]$py)
      $g.RotateTransform([single]($tang + $o * 34))
      $g.TranslateTransform(70, 0)
      $leaf = Grad -70 0 70 0 '#9fbf5a' '#4f7a2a'
      $g.FillEllipse($leaf, -74, -28, 148, 56)
      $g.DrawEllipse((PenOf '#233a12' 5), -74, -28, 148, 56)
      $g.Restore($gst)
    }
  }
}
Disc $g (Br '#000000' 80) 512 538 230
$hx = HexPts 512 520 235
$g.FillPolygon((Grad 300 300 720 760 '#f0cf7a' '#b07a2c'), $hx); $g.DrawPolygon((PenOf '#2c1a0c' 16), $hx)
$hy = HexPts 512 520 170; $g.DrawPolygon((PenOf '#2c1a0c' 6), $hy)
$sp = New-Object System.Drawing.Drawing2D.GraphicsPath
$sp.AddPolygon(@((Pt 512 380), (Pt 548 470), (Pt 548 590), (Pt 512 640), (Pt 476 590), (Pt 476 470)))
$g.FillPath((Br '#2c1a0c'), $sp)
$g.FillRectangle((Br '#2c1a0c'), 420, 585, 184, 26)
$g.Dispose(); $b.Save("$Out\concept-c-laurel-hex.png"); $b.Dispose()

# ---------- contact sheet: each concept at 180, 120 and 60 px, with the rounded-square mask iOS applies
$names = @('concept-a-shield-hex', 'concept-b-plumed-helmet', 'concept-c-laurel-hex')
$sheet = New-Object System.Drawing.Bitmap 760, 760
$g = [System.Drawing.Graphics]::FromImage($sheet); $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'
$g.Clear((C '#e9e6df'))
$f = New-Object System.Drawing.Font 'Georgia', 14
$row = 0
foreach ($n in $names) {
  $img = [System.Drawing.Image]::FromFile((Resolve-Path "$Out\$n.png"))
  $x = 40
  foreach ($sz in @(180, 120, 60)) {
    $y = 50 + $row * 240
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath; $r = $sz * 0.2237 * 2
    $path.AddArc($x, $y, $r, $r, 180, 90); $path.AddArc($x + $sz - $r, $y, $r, $r, 270, 90); $path.AddArc($x + $sz - $r, $y + $sz - $r, $r, $r, 0, 90); $path.AddArc($x, $y + $sz - $r, $r, $r, 90, 90); $path.CloseFigure()
    $g.SetClip($path); $g.DrawImage($img, $x, $y, $sz, $sz); $g.ResetClip()
    $x += $sz + 50
  }
  $g.DrawString($n.Replace('concept-', '').Replace('-', ' '), $f, (Br '#2c1a0c'), 40, 20 + $row * 240)
  $img.Dispose(); $row++
}
$g.Dispose(); $sheet.Save("$Out\contact-sheet.png"); $sheet.Dispose()
Write-Output "done"
