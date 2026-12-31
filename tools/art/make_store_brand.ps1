# Tactia wordmark and store graphics, composed from the game's own title painting and the Cinzel font (OFL). No image model is called.
# Run from the repository root:  powershell -File tools\art\make_store_brand.ps1
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$root = (Get-Location).Path
$out = Join-Path $root "docs\store\brand"
New-Item -ItemType Directory -Force -Path $out | Out-Null

$fonts = New-Object System.Drawing.Text.PrivateFontCollection
$fonts.AddFontFile((Join-Path $root "Assets\Game\Resources\Fonts\Cinzel.ttf"))
$family = $fonts.Families[0]
$art = [System.Drawing.Image]::FromFile((Join-Path $root "Assets\Game\Resources\Art\title.jpg"))

function NewCanvas($w, $h) {
    $b = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($b)
    $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    return @($b, $g)
}

# Fill the canvas with the painting (cover crop, centred on $focus across the width).
function Cover($g, $w, $h, $focus) {
    $inset = 12; $aw = $art.Width - 2 * $inset; $ah = $art.Height - 2 * $inset
    $scale = [Math]::Max($w / $aw, $h / $ah)
    $sw = $w / $scale; $sh = $h / $scale
    $sx = [Math]::Max($inset, [Math]::Min($inset + $aw - $sw, $art.Width * $focus - $sw / 2))
    $sy = ($art.Height - $sh) / 2
    $dst = New-Object System.Drawing.RectangleF 0, 0, $w, $h
    $src = New-Object System.Drawing.RectangleF $sx, $sy, $sw, $sh
    $g.DrawImage($art, $dst, $src, [System.Drawing.GraphicsUnit]::Pixel)
}

# The wordmark: gold capitals with a dark ink outline and a soft drop shadow, centred on ($cx,$cy), $width wide.
function Wordmark($g, $cx, $cy, $width) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath ([System.Drawing.Drawing2D.FillMode]::Winding)
    $path.AddString("TACTIA", $family, [int][System.Drawing.FontStyle]::Bold, 100, (New-Object System.Drawing.PointF 0, 0), [System.Drawing.StringFormat]::GenericTypographic)
    $r = $path.GetBounds()
    $s = $width / $r.Width
    $m = New-Object System.Drawing.Drawing2D.Matrix
    $m.Translate([single]($cx - $width / 2), [single]($cy - $r.Height * $s / 2))
    $m.Scale([single]$s, [single]$s)
    $m.Translate([single](-$r.X), [single](-$r.Y))
    $path.Transform($m)
    $u = $width / 100.0
    $shadow = $path.Clone(); $sm = New-Object System.Drawing.Drawing2D.Matrix; $sm.Translate([single]($u * 0.8), [single]($u * 1.0)); $shadow.Transform($sm)
    $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(130, 0, 0, 0))), $shadow)
    $pen = New-Object System.Drawing.Pen ([System.Drawing.ColorTranslator]::FromHtml("#2B1D10")), ([single]($u * 1.6))
    $pen.LineJoin = 'Round'
    $g.DrawPath($pen, $path)
    $b = $path.GetBounds()
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush((New-Object System.Drawing.PointF 0, ($b.Top - 1)), (New-Object System.Drawing.PointF 0, ($b.Bottom + 1)), [System.Drawing.ColorTranslator]::FromHtml("#F6E3A8"), [System.Drawing.ColorTranslator]::FromHtml("#C79A45"))
    $g.FillPath($grad, $path)
}

# A dark band behind the wordmark so it reads on any part of the painting.
function Veil($g, $w, $cy, $half) {
    $rect = New-Object System.Drawing.RectangleF 0, ($cy - $half), $w, (2 * $half)
    $br = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, [System.Drawing.Color]::Transparent, [System.Drawing.Color]::Transparent, 90)
    $blend = New-Object System.Drawing.Drawing2D.ColorBlend 3
    $blend.Colors = @([System.Drawing.Color]::FromArgb(0, 20, 12, 6), [System.Drawing.Color]::FromArgb(150, 20, 12, 6), [System.Drawing.Color]::FromArgb(0, 20, 12, 6))
    $blend.Positions = @(0.0, 0.5, 1.0)
    $br.InterpolationColors = $blend
    $g.FillRectangle($br, $rect)
}

# name, width, height, horizontal focus in the painting, wordmark centre (share of height), wordmark width (share of width)
$sizes = @(
    @("play-feature-1024x500",       1024, 500, 0.50, 0.50, 0.62),
    @("steam-header-920x430",         920, 430, 0.50, 0.50, 0.66),
    @("steam-small-462x174",          462, 174, 0.50, 0.50, 0.78),
    @("steam-main-1232x706",         1232, 706, 0.50, 0.30, 0.62),
    @("steam-vertical-748x896",       748, 896, 0.42, 0.22, 0.82),
    @("steam-library-600x900",        600, 900, 0.42, 0.22, 0.84)
)
foreach ($z in $sizes) {
    $name, $w, $h, $focus, $cyf, $wf = $z
    $b, $g = NewCanvas $w $h
    Cover $g $w $h $focus
    Veil $g $w ($h * $cyf) ($w * $wf * 0.2)
    Wordmark $g ($w / 2) ($h * $cyf) ($w * $wf)
    $b.Save((Join-Path $out "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $b.Dispose()
}

$b, $g = NewCanvas 1600 400
Wordmark $g 800 200 1500
$b.Save((Join-Path $out "wordmark-1600x400.png"), [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $b.Dispose(); $art.Dispose()
Write-Host "written to $out"
