<#
Makes a deterministic battle video from the Windows build.

  .\make-video.ps1 -Exe "C:\path\Refought.exe" -Battle cannae -Side 0 -Seed 12345 -Out cannae.mp4

The game plays itself with the given seed (RecordingOptions.cs) and writes PNG frames; ffmpeg turns them into an
H.264 mp4 (plays on every phone and social site). Same seed, same video. Needs ffmpeg on PATH.
#>
param(
    [Parameter(Mandatory)] [string] $Exe,
    [string] $Battle = "cannae",
    [int] $Side = 0,
    [uint64] $Seed = 12345,
    [int] $Fps = 30,
    [int] $Width = 1920,
    [int] $Height = 1080,
    [int] $MaxSeconds = 300,
    [string] $Out = "battle.mp4"
)
$ErrorActionPreference = "Stop"
$frames = Join-Path ([IO.Path]::GetTempPath()) ("refought_frames_" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $frames | Out-Null
try {
    & $Exe -screen-fullscreen 0 -screen-width $Width -screen-height $Height -record $frames -battle $Battle -side $Side -seed $Seed -fps $Fps -maxseconds $MaxSeconds | Out-Null
    $count = (Get-ChildItem $frames -Filter "frame_*.png").Count
    if ($count -lt 10) { throw "Only $count frames were written; the game did not record." }
    $ErrorActionPreference = "Continue"
    ffmpeg -loglevel error -y -framerate $Fps -i (Join-Path $frames "frame_%06d.png") -c:v libx264 -pix_fmt yuv420p -crf 18 -movflags +faststart $Out
    if ($LASTEXITCODE -ne 0) { throw "ffmpeg failed ($LASTEXITCODE)" }
    Write-Host "Wrote $Out ($count frames)"
}
finally { Remove-Item $frames -Recurse -Force -ErrorAction SilentlyContinue }
