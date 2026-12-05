# Draws three era-neutral, text-free app icon concepts (1024x1024 PNG) and a contact sheet with GDI+. No image model, no downloads.
#   powershell -File tools/art/make_icon_concepts_neutral.ps1
param([string]$Out = "docs/design/icon-concepts-neutral")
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


function Hexes($g, $centres, $r, $fill, $line, $lw) { foreach ($c in $centres) { $p = HexPts $c[0] $c[1] $r; $g.FillPolygon((Br $fill), $p); $g.DrawPolygon((PenOf $line $lw), $p) } }
# pointy hex grid centres: width = sqrt3 * r
function Board($cx, $cy, $r, $gap) { $w = [Math]::Sqrt(3) * ($r + $gap); $res = @(); $res += ,@($cx, $cy); for ($k = 0; $k -lt 6; $k++) { $a = [Math]::PI / 180 * (60 * $k); $res += ,@(($cx + $w * [Math]::Cos($a)), ($cy + $w * [Math]::Sin($a))) }; return $res }

# ---------- D: hex board, one standard, an arrow of orders
$b, $g = NewCanvas
$g.FillRectangle((Grad 0 0 $S $S '#2f4a3a' '#14241c'), 0, 0, $S, $S)
$cs = Board 512 560 150 -4
Hexes $g $cs 138 '#cdbb86' '#2c1a0c' 8
# tint two hexes: water and hill
$g.FillPolygon((Br '#6f93a8'), (HexPts $cs[3][0] $cs[3][1] 138)); $g.DrawPolygon((PenOf '#2c1a0c' 8), (HexPts $cs[3][0] $cs[3][1] 138))
$g.FillPolygon((Br '#9c8a58'), (HexPts $cs[5][0] $cs[5][1] 138)); $g.DrawPolygon((PenOf '#2c1a0c' 8), (HexPts $cs[5][0] $cs[5][1] 138))
# orders arrow from lower-left hex to centre
$ap = PenOf '#a63a2e' 26; $ap.StartCap = 'Round'; $ap.EndCap = 'Round'; $ap.DashStyle = 'Solid'
$g.DrawBezier($ap, (Pt $cs[4][0] ($cs[4][1] + 10)), (Pt ($cs[4][0] - 10) ($cs[4][1] - 110)), (Pt ($cs[1][0] - 120) ($cs[1][1] + 120)), (Pt ($cs[1][0] - 90) ($cs[1][1] + 70)))
$g.FillPolygon((Br '#a63a2e'), @((Pt 330 640), (Pt 440 640), (Pt 400 740)))
# standard: pole on the centre hex with a swallow-tail pennant
$g.DrawLine((PenOf '#2c1a0c' 20), 512, 250, 512, 600)
$g.DrawLine((PenOf '#e6c25a' 10), 512, 250, 512, 600)
Disc $g (Br '#e6c25a') 512 240 18
$fl = @((Pt 520 262), (Pt 740 300), (Pt 690 350), (Pt 740 410), (Pt 520 440))
$g.FillPolygon((Grad 520 262 740 440 '#d8493a' '#8a241c'), $fl); $g.DrawPolygon((PenOf '#2c1a0c' 8), $fl)
Disc $g (Br '#f0d28a') 600 350 24
$g.Dispose(); $b.Save("$Out\concept-d-board-standard-orders.png"); $b.Dispose()

# ---------- E: before / after, a ghosted real history behind a solid player version
$b, $g = NewCanvas
$g.FillRectangle((Grad 0 0 $S $S '#1f2f4a' '#0c1626'), 0, 0, $S, $S)
$ghost = HexPts 430 450 300
$g.FillPolygon((Br '#e6d4a9' 40), $ghost)
$dp = PenOf '#e6d4a9' 14; $dp.DashStyle = 'Dash'; $g.DrawPolygon($dp, $ghost)
$front = HexPts 600 580 300
$g.FillPolygon((Br '#000000' 90), (HexPts 610 596 300))
$g.FillPolygon((Grad 300 300 900 880 '#f0cf7a' '#b07a2c'), $front); $g.DrawPolygon((PenOf '#2c1a0c' 16), $front)
$h3 = HexPts 600 580 215; $g.DrawPolygon((PenOf '#2c1a0c' 6), $h3)
# a path inside the solid hex: the player's line that departs from the ghost's
$pp = PenOf '#a63a2e' 26; $pp.StartCap = 'Round'; $pp.EndCap = 'Round'
$g.DrawBezier($pp, (Pt 470 700), (Pt 520 520), (Pt 620 640), (Pt 730 470))
Disc $g (Br '#2c1a0c') 470 700 26; Disc $g (Br '#a63a2e') 730 470 30; Ring $g (PenOf '#2c1a0c' 8) 730 470 30
# the same start on the ghost, dashed, going somewhere else
$gp = PenOf '#e6d4a9' 12; $gp.DashStyle = 'Dash'; $gp.StartCap = 'Round'
$g.DrawBezier($gp, (Pt 330 540), (Pt 360 380), (Pt 440 420), (Pt 520 300))
$g.Dispose(); $b.Save("$Out\concept-e-before-after-hex.png"); $b.Dispose()

# ---------- F: map pin on a gridded hex campaign map with a compass star
$b, $g = NewCanvas
$g.FillRectangle((Grad 0 0 $S $S '#7a5a32' '#3a2814'), 0, 0, $S, $S)
$hx = HexPts 512 520 400
$g.FillPolygon((Br '#000000' 90), (HexPts 512 540 400))
$g.FillPolygon((Grad 200 160 800 880 '#ecdcae' '#c8b27a'), $hx); $g.DrawPolygon((PenOf '#2c1a0c' 18), $hx)
$gridp = PenOf '#2c1a0c' 4
foreach ($c in (Board 512 520 110 0)) { $g.DrawPolygon($gridp, (HexPts $c[0] $c[1] 104)) }
$g.DrawPolygon($gridp, (HexPts 512 520 104))
foreach ($k in 0..5) { $a = [Math]::PI / 180 * (60 * $k - 30); $pc = @(($512 = 512 + 190 * [Math]::Cos($a)), (520 + 190 * [Math]::Sin($a))) }
# compass star behind the pin
$star = New-Object System.Drawing.Drawing2D.GraphicsPath
$pts = @(); for ($k = 0; $k -lt 8; $k++) { $a = [Math]::PI / 4 * $k - [Math]::PI / 2; $r = $(if ($k % 2 -eq 0) { 300 } else { 90 }); $pts += (Pt (512 + $r * [Math]::Cos($a)) (540 + $r * [Math]::Sin($a))) }
$g.FillPolygon((Br '#2c1a0c' 70), $pts)
# pin
$pin = New-Object System.Drawing.Drawing2D.GraphicsPath
$pin.AddBezier((Pt 512 840), (Pt 330 620), (Pt 330 320), (Pt 512 320))
$pin.AddBezier((Pt 512 320), (Pt 694 320), (Pt 694 620), (Pt 512 840))
$g.FillPath((Br '#000000' 80), $pin)
$m = New-Object System.Drawing.Drawing2D.Matrix; $m.Translate(-8, -14); $pin.Transform($m)
$g.FillPath((Grad 340 320 690 840 '#d8493a' '#7e1c16'), $pin); $g.DrawPath((PenOf '#2c1a0c' 14), $pin)
$hh = HexPts 504 520 78; $g.FillPolygon((Br '#ecdcae'), $hh); $g.DrawPolygon((PenOf '#2c1a0c' 10), $hh)
$g.Dispose(); $b.Save("$Out\concept-f-map-pin-hex.png"); $b.Dispose()

# ---------- contact sheet
$names = @('concept-d-board-standard-orders', 'concept-e-before-after-hex', 'concept-f-map-pin-hex')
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
