# Draws the generals UI mockups (932x430 landscape, GDI+) into docs/design/generals-ui/. Mockups only: placeholder portraits, sample text.
#   powershell -ExecutionPolicy Bypass -File tools/art/make_generals_mockups.ps1
param([string]$Out = "docs/design/generals-ui")
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force $Out | Out-Null
$W = 932; $H = 430
function C($hex, $a = 255) { [System.Drawing.Color]::FromArgb($a, [System.Drawing.ColorTranslator]::FromHtml($hex)) }
function Br($hex, $a = 255) { New-Object System.Drawing.SolidBrush (C $hex $a) }
function Pn($hex, $w) { $p = New-Object System.Drawing.Pen (C $hex), $w; $p.LineJoin = 'Round'; $p }
function Fnt($size, $style = 'Regular') { New-Object System.Drawing.Font 'Georgia', $size, ([System.Drawing.FontStyle]$style), 'Pixel' }
$INK = '#2c1a0c'; $PARCH = '#e6d4a9'; $BTN = '#cdb07b'
function New-Shot() { $b = New-Object System.Drawing.Bitmap $W, $H; $g = [System.Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAlias'; return @($b, $g) }
function RR($x, $y, $w, $h, $r) { $p = New-Object System.Drawing.Drawing2D.GraphicsPath; $d = 2 * $r; $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90); $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90); $p.CloseFigure(); $p }
function Box($g, $x, $y, $w, $h, $fill, $line = $INK, $lw = 2, $r = 6) { $p = RR $x $y $w $h $r; $g.FillPath((Br $fill), $p); $g.DrawPath((Pn $line $lw), $p) }
function Txt($g, $s, $x, $y, $size, $style = 'Regular', $col = $INK, $w = 0, $center = $false) {
  $f = Fnt $size $style; $sf = New-Object System.Drawing.StringFormat
  if ($center) { $sf.Alignment = 'Center' }
  if ($w -gt 0) { $g.DrawString($s, $f, (Br $col), (New-Object System.Drawing.RectangleF $x, $y, $w, 200), $sf) } else { $g.DrawString($s, $f, (Br $col), $x, $y) }
}
function Backdrop($g) { $g.FillRectangle((New-Object System.Drawing.Drawing2D.LinearGradientBrush((New-Object System.Drawing.Point 0, 0), (New-Object System.Drawing.Point 0, $H), (C '#a58d6a'), (C '#4d3a26'))), 0, 0, $W, $H) }
function Portrait($g, $x, $y, $w, $h, $tint, $locked) {
  $g.FillRectangle((Br $tint), $x, $y, $w, $h)
  $cx = $x + $w / 2
  $g.FillEllipse((Br '#2c1a0c' 170), $cx - $w * 0.2, $y + $h * 0.22, $w * 0.4, $h * 0.38)
  $g.FillPie((Br '#2c1a0c' 170), $cx - $w * 0.42, $y + $h * 0.62, $w * 0.84, $h * 0.8, 180, 180)
  $g.DrawRectangle((Pn $INK 2), $x, $y, $w, $h)
  if ($locked) { $g.FillRectangle((Br '#000000' 95), $x, $y, $w, $h) }
}
function Lock($g, $x, $y) { $g.FillRectangle((Br '#2c1a0c'), $x, $y + 7, 16, 12); $g.DrawArc((Pn '#2c1a0c' 3), $x + 3, $y, 10, 14, 180, 180) }
function Badge($g, $x, $y, $w, $text, $fill, $fg = '#ffffff') { Box $g $x $y $w 20 $fill $INK 1.5 9; Txt $g $text $x ($y + 2) 12 'Bold' $fg $w $true }
function Save($b, $g, $name) { $g.Dispose(); $b.Save("$Out\$name.png"); $b.Dispose() }
function Note($g, $s) { Txt $g $s 8 ($H - 18) 11 'Italic' '#fff2c0' }

# ---------------- 1. choose your general
$b, $g = New-Shot; Backdrop $g
Box $g 20 12 892 406 $PARCH
Txt $g 'Choose your general' 20 18 26 'Bold' $INK 892 $true
Txt $g 'Battle of Cannae, Rome   -   the roster scrolls sideways' 20 52 13 'Italic' '#5a4023' 892 $true
$cards = @(
  @{ n = 'No general'; sub = 'Classic'; p = ''; a = 'The battle as it was. Your score counts on the leaderboard.'; t = '#8a7a58'; k = 'classic' },
  @{ n = 'Aemilius Paullus'; sub = 'Rome  -  Home: Cannae'; p = 'Rallying +5, men start +2 morale'; a = 'Close the ranks: holding units +20 defence for a turn'; t = '#8e3a2e'; k = 'free' },
  @{ n = 'Hannibal'; sub = 'Carthage  -  Home: Cannae'; p = 'Flank and rear attacks +10%'; a = 'The jaws close: flank and rear attacks +20% for a turn'; t = '#7a5a1e'; k = 'locked' },
  @{ n = 'Scipio Africanus'; sub = 'Rome'; p = 'Flank hits on you -10%'; a = 'Reform the line: turn your army to face the enemy'; t = '#5a2a2a'; k = 'trial' }
)
$x = 34
foreach ($c in $cards) {
  $sel = $c.k -eq 'classic'
  Box $g $x 78 196 290 ($(if ($sel) { '#f1e3bd' } else { '#dcc796' })) ($(if ($sel) { '#b8461f' } else { $INK })) ($(if ($sel) { 5 } else { 2 }))
  Portrait $g ($x + 12) 90 172 92 $c.t ($c.k -eq 'locked')
  if ($c.k -eq 'locked') { Lock $g ($x + 90) 120 }
  Txt $g $c.n ($x + 8) 186 15 'Bold' $INK 180 $true
  Txt $g $c.sub ($x + 8) 205 11 'Italic' '#5a4023' 180 $true
  if ($c.p) { Txt $g ('Always: ' + $c.p) ($x + 10) 224 11 'Regular' $INK 178 }
  Txt $g ($(if ($c.p) { 'Once: ' + $c.a } else { $c.a })) ($x + 10) ($(if ($c.p) { 262 } else { 224 })) 11 'Regular' $INK 178
  switch ($c.k) {
    'classic' { Badge $g ($x + 48) 340 100 'RANKED' '#2f6b3a' }
    'free'    { Badge $g ($x + 48) 340 100 'FREE' '#2f6b3a' }
    'locked'  { Badge $g ($x + 38) 322 120 'Locked  $2.99' '#6a4a1a' }
    'trial'   { Badge $g ($x + 38) 322 120 'Locked  $1.99' '#6a4a1a' }
  }
  if ($c.k -eq 'locked' -or $c.k -eq 'trial') {
    Box $g ($x + 12) 346 84 24 $BTN $INK 1.5 5; Txt $g 'Try free' ($x + 12) 350 12 'Bold' $INK 84 $true
    Box $g ($x + 100) 346 84 24 $BTN $INK 1.5 5; Txt $g 'Buy' ($x + 100) 350 12 'Bold' $INK 84 $true
  }
  $x += 208
}
Txt $g '>' 893 210 28 'Bold' '#5a4023'
Badge $g 50 68 96 'SELECTED' '#b8461f'
Box $g 34 380 230 30 $BTN $INK 2 6; Txt $g 'Restore purchases' 34 385 13 'Bold' $INK 230 $true
Box $g 600 380 150 30 $BTN $INK 2 6; Txt $g '< Back' 600 385 14 'Bold' $INK 150 $true
Box $g 760 380 140 30 '#d9b45a' $INK 2.5 6; Txt $g 'Deploy' 760 384 15 'Bold' $INK 140 $true
Txt $g 'Classic: ranked' 280 386 13 'Bold' '#2f6b3a' 300 $true
Save $b $g '1-choose-general'

# ---------------- 2. battle HUD with the ability button (4 states as strips)
$b, $g = New-Shot; Backdrop $g
$g.FillRectangle((Br '#b9a373'), 0, 60, $W, 290)   # stand-in for the map
$sx = 30
$states = @(
  @{ t = 'Ready'; sub = 'tap to use'; a = $true; fill = '#d9b45a'; line = $INK },
  @{ t = 'Aiming'; sub = 'pick a formation'; a = $true; fill = '#f0d28a'; line = '#b8461f' },
  @{ t = 'Queued'; sub = 'Undo before End Turn'; a = $true; fill = '#9fbf7a'; line = '#2f6b3a' },
  @{ t = 'Used'; sub = 'Used turn 4'; a = $false; fill = '#b7aa8e'; line = '#7a6d55' }
)
foreach ($s in $states) {
  Box $g $sx 14 210 330 '#e6d4a9'
  Txt $g ('State: ' + $s.t) ($sx) 20 14 'Bold' $INK 210 $true
  # the HUD bar slice
  Box $g ($sx + 8) 56 194 270 '#d8c291' $INK 1.5 5
  Txt $g 'Turn 5 of 12' ($sx + 8) 62 11 'Regular' $INK 194 $true
  Box $g ($sx + 16) 86 178 30 $BTN $INK 1.5 5; Txt $g 'End turn' ($sx + 16) 91 13 'Bold' $INK 178 $true
  # ability button: portrait chip + name + sub
  Box $g ($sx + 16) 128 178 56 $s.fill $s.line 3 7
  Portrait $g ($sx + 22) 134 34 44 '#7a5a1e' (-not $s.a)
  Txt $g 'The jaws close' ($sx + 62) 138 12 'Bold' $INK 130
  Txt $g $s.sub ($sx + 62) 158 10 'Italic' '#3c2a14' 130
  $line = switch ($s.t) { 'Ready' { 'Once per battle. Flank and rear attacks +20% this turn.' } 'Aiming' { 'Highlighted formations can be chosen. Tap one, or Cancel.' } 'Queued' { 'Active this turn. Tap the button to take it back.' } default { 'Spent. It cannot be used again in this battle.' } }
  Txt $g $line ($sx + 14) 196 11 'Regular' $INK 184
  if ($s.t -eq 'Aiming') { Box $g ($sx + 16) 250 178 28 $BTN $INK 1.5 5; Txt $g 'Cancel' ($sx + 16) 254 13 'Bold' $INK 178 $true }
  if ($s.t -eq 'Used') { Txt $g 'Greyed, never hidden: the player always sees it was spent.' ($sx + 14) 250 10 'Italic' '#5a4023' 184 }
  $sx += 224
}
Txt $g 'Turn summary line after use:   Hannibal: The jaws close' 30 360 14 'Italic' '#fff2c0'
Txt $g 'Ability effects are always written in words, never colour alone.' 30 384 12 'Regular' '#fff2c0'
Save $b $g '2-ability-button'

# ---------------- 3. settings with Restore purchases
$b, $g = New-Shot; Backdrop $g
Box $g 150 10 632 410 $PARCH
Txt $g 'Settings' 150 16 24 'Bold' $INK 632 $true
$rows = @('Sound  -  On', 'Text size  -  Normal', 'Colour-blind markers  -  Off', 'Reduce motion  -  Off')
$y = 56
foreach ($r in $rows) { Box $g 172 $y 588 34 $BTN $INK 1.5 5; Txt $g $r 186 ($y + 6) 14 'Regular' $INK; $y += 40 }
Txt $g 'PURCHASES' 172 ($y + 2) 12 'Bold' '#5a4023'
Box $g 172 ($y + 22) 588 38 '#dcc796' '#b8461f' 3 5; Txt $g 'Restore purchases' 186 ($y + 29) 15 'Bold' $INK
Txt $g 'Re-installed or new phone? Gets back packs and generals you bought.' 186 ($y + 66) 11 'Italic' '#5a4023'
Txt $g 'Result: "Restored 3 purchases" or "Nothing to restore for this account."' 186 ($y + 84) 11 'Italic' '#5a4023'
Box $g 172 372 588 36 $BTN $INK 2 6; Txt $g '< Back' 172 378 14 'Bold' $INK 588 $true
Save $b $g '3-settings-restore'

# ---------------- 4. pre-battle labelling and result screen
$b, $g = New-Shot; Backdrop $g
Box $g 20 12 440 406 $PARCH
Txt $g 'Before the battle' 20 18 20 'Bold' $INK 440 $true
Box $g 36 56 408 94 '#f1e3bd' '#2f6b3a' 4 7
Txt $g 'Classic' 52 62 18 'Bold' $INK; Badge $g 360 64 70 'RANKED' '#2f6b3a'
Txt $g 'No general. Your score counts on the leaderboard and your rank.' 52 94 12 'Regular' $INK 380
Box $g 36 160 408 94 '#dcc796' $INK 2 7
Portrait $g 48 170 52 74 '#7a5a1e' $false
Txt $g 'With a general:  Hannibal' 112 166 16 'Bold' $INK; Badge $g 340 168 90 'UNRANKED' '#6a4a1a'
Txt $g 'Passive and ability on. Personal best only, no leaderboard.' 112 196 12 'Regular' $INK 320
Txt $g 'Tap to change general' 112 226 11 'Italic' '#5a4023'
Txt $g 'The two choices sit side by side and read the same size: neither is the default look of "better".' 36 266 11 'Italic' '#5a4023' 408
Box $g 36 372 190 34 $BTN $INK 2 6; Txt $g '< Back' 36 378 14 'Bold' $INK 190 $true
Box $g 254 372 190 34 '#d9b45a' $INK 2.5 6; Txt $g 'Deploy' 254 377 15 'Bold' $INK 190 $true
Box $g 480 12 432 406 $PARCH
Txt $g 'Victory' 480 18 24 'Bold' $INK 432 $true
Txt $g '74 points (Hannibal scored 61)   with Hannibal' 480 54 13 'Bold' $INK 432 $true
Badge $g 596 78 200 'UNRANKED: personal best' '#6a4a1a'
Txt $g 'Your best with Hannibal: 74' 500 112 13 'Regular' $INK 392 $true
Txt $g 'Classic result (ranked):  none yet, play with no general to rank.' 500 134 12 'Italic' '#5a4023' 392 $true
Box $g 506 380 190 30 $BTN $INK 2 6; Txt $g 'Play again' 506 384 13 'Bold' $INK 190 $true
Box $g 706 380 190 30 $BTN $INK 2 6; Txt $g 'Main menu' 706 384 13 'Bold' $INK 190 $true
Txt $g 'For Classic results the badge reads RANKED (green), with the usual leaderboard button.' 500 170 11 'Italic' '#5a4023' 392
Save $b $g '4-labels-prebattle-result'
Write-Output done
