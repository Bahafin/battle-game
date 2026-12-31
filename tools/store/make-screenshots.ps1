<#
Makes App Store screenshots from the Windows build, for every battle and every required size.

  .\make-screenshots.ps1 -Exe "C:\path\Refought.exe" -Out "..\..\docs\store\screenshots"
  .\make-screenshots.ps1 -Exe ... -Battles cannae -Sizes iphone-landscape     # just one

The game plays itself (RecordingOptions-style, see ShotOptions.cs) with a fixed seed and saves four PNGs per run:
1-briefing, 2-fight (a hit landing), 3-summary (the end-of-turn card) and 4-result. The normal interface stays on.
Nothing is saved, no score is sent, tips are off. Same seed and build give the same pictures.

A window cannot be bigger than the desktop, so the game runs in a smaller window and Unity saves the PNG at a multiple
of it (-shot-super). The window is sized so the interface has the size, in points, it has on the device:
  iphone-landscape  window 956x440    x3 = 2868x1320   (6.9-inch iPhone)               default
  ipad-landscape    window 1376x1032  x2 = 2752x2064   (13-inch iPad)                  default
  iphone-portrait   window 440x956    x3 = 1320x2868   (6.9-inch iPhone, portrait)     optional
The app is landscape-only on iPhone and iPad (see Build settings), so only the landscape sizes are made by default. The
portrait iPhone size is available but the interface is not designed for it (the turn summary squeezes the map), so do not
upload it unless portrait is added to the game. A 13-inch iPad portrait picture (2064x2752) needs a 1032x1376 window, which
does not fit a 1080-pixel desktop.

Needs a desktop at least 1080 pixels high (the iPad window is 1032 high; it may overlap the taskbar).
#>
param(
    [Parameter(Mandatory)] [string] $Exe,
    [string] $Out = "docs\store\screenshots",
    [string[]] $Battles = @("cannae", "thermopylae", "marathon", "leuctra"),
    [string[]] $Sizes = @("iphone-landscape", "ipad-landscape"),
    [int] $Side = 0,
    [uint64] $Seed = 7,
    [int] $Turn = 3,
    [int] $Minutes = 4
)
$ErrorActionPreference = "Stop"
$table = @{
    "iphone-landscape" = @{ W = 956;  H = 440;  Super = 3; Ui = 0 }
    "ipad-landscape"   = @{ W = 1376; H = 1032; Super = 2; Ui = 0 }
    "iphone-portrait"  = @{ W = 440;  H = 956;  Super = 3; Ui = 0 }
}
New-Item -ItemType Directory -Force -Path $Out | Out-Null
foreach ($size in $Sizes) {
    $t = $table[$size]
    if (-not $t) { throw "Unknown size '$size'. Use: $($table.Keys -join ', ')" }
    foreach ($battle in $Battles) {
        $dir = Join-Path $Out $size
        $tmp = Join-Path ([IO.Path]::GetTempPath()) ("refought_shots_" + [guid]::NewGuid().ToString("N"))
        $args = @("-screen-fullscreen", "0", "-screen-width", $t.W, "-screen-height", $t.H,
                  "-shots", $tmp, "-battle", $battle, "-side", $Side, "-seed", $Seed, "-shot-turn", $Turn, "-shot-super", $t.Super)
        if ($t.Ui -gt 0) { $args += @("-ui-scale", $t.Ui.ToString([Globalization.CultureInfo]::InvariantCulture)) }
        Write-Host "$size $battle ..."
        $p = Start-Process -FilePath $Exe -ArgumentList $args -PassThru
        if (-not $p.WaitForExit($Minutes * 60000)) { $p.Kill(); throw "$battle ($size) took more than $Minutes minutes" }
        $files = Get-ChildItem $tmp -Filter *.png -ErrorAction SilentlyContinue
        if ($files.Count -lt 4) { throw "$battle ($size): only $($files.Count) of 4 screenshots were written" }
        New-Item -ItemType Directory -Force -Path $dir | Out-Null
        foreach ($f in $files) { Move-Item $f.FullName (Join-Path $dir $f.Name) -Force }
        Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
    }
}
Write-Host "Done. Screenshots are in $Out"
