<#
Builds a "before / after" video for one battle: what was set up in history, the game footage, then what really happened.

  .\before-after.ps1 -Clip marathon-seed490.mp4 -BattleJson ..\..\Assets\Game\Resources\Battles\marathon.json -Out marathon-story.mp4

Cards are drawn by ffmpeg (title, the briefing, then the "what really happened" text from the battle file), so the
words always match the game data. Needs ffmpeg on PATH and Georgia/Arial in C:\Windows\Fonts.
#>
param(
    [Parameter(Mandatory)] [string] $Clip,
    [Parameter(Mandatory)] [string] $BattleJson,
    [string] $Out = "story.mp4",
    [int] $Width = 1280,
    [int] $Height = 720,
    [int] $Fps = 30
)
$ErrorActionPreference = "Stop"
$battle = Get-Content $BattleJson -Raw -Encoding UTF8 | ConvertFrom-Json
$work = Join-Path ([IO.Path]::GetTempPath()) ("refought_story_" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $work | Out-Null

function Wrap([string]$text, [int]$cols) {
    $lines = @(); $line = ""
    foreach ($w in ($text -split "\s+")) {
        if (($line + " " + $w).Trim().Length -gt $cols) { $lines += $line.Trim(); $line = $w } else { $line = ($line + " " + $w) }
    }
    $lines += $line.Trim()
    return ($lines -join "`n")
}

function FontPath([string]$name) { return ("C\:/Windows/Fonts/" + $name) }

function Card([string]$file, [string]$title, [string]$subtitle, [string]$body, [int]$seconds) {
    $tf = Join-Path $work ([guid]::NewGuid().ToString("N") + ".txt")
    $sf = Join-Path $work ([guid]::NewGuid().ToString("N") + ".txt")
    $bf = Join-Path $work ([guid]::NewGuid().ToString("N") + ".txt")
    [IO.File]::WriteAllText($tf, $title, (New-Object Text.UTF8Encoding $false))
    [IO.File]::WriteAllText($sf, $subtitle, (New-Object Text.UTF8Encoding $false))
    [IO.File]::WriteAllText($bf, (Wrap $body 62), (New-Object Text.UTF8Encoding $false))
    $esc = { param($p) ($p -replace "\\", "/" -replace ":", "\:") }
    $t = & $esc $tf; $s = & $esc $sf; $b = & $esc $bf
    $georgia = FontPath "georgia.ttf"; $arial = FontPath "arial.ttf"
    $vf = "drawtext=fontfile='$georgia':textfile='$t':fontsize=54:fontcolor=0xF2E6C8:x=(w-text_w)/2:y=70," +
          "drawtext=fontfile='$arial':textfile='$s':fontsize=26:fontcolor=0xC9B98F:x=(w-text_w)/2:y=140," +
          "drawtext=fontfile='$georgia':textfile='$b':fontsize=30:fontcolor=0xF2E6C8:line_spacing=10:x=(w-text_w)/2:y=215," +
          "fade=t=in:st=0:d=0.6,fade=t=out:st=$($seconds - 0.6):d=0.6"
    ffmpeg -loglevel error -y -f lavfi -i "color=c=0x2B1D14:s=${Width}x${Height}:r=${Fps}:d=${seconds}" -vf $vf -c:v libx264 -pix_fmt yuv420p $file
    if ($LASTEXITCODE -ne 0) { throw "ffmpeg card failed" }
}

try {
    $sub = "$($battle.year)"
    Card (Join-Path $work "1.mp4") $battle.name $sub $battle.briefing 16
    Card (Join-Path $work "3.mp4") "What really happened" $sub $battle.historySummary 18
    ffmpeg -loglevel error -y -i $Clip -vf "scale=${Width}:${Height}:force_original_aspect_ratio=decrease,pad=${Width}:${Height}:(ow-iw)/2:(oh-ih)/2,fps=$Fps,format=yuv420p" -c:v libx264 -crf 18 (Join-Path $work "2.mp4")
    if ($LASTEXITCODE -ne 0) { throw "ffmpeg clip failed" }
    $list = Join-Path $work "list.txt"
    "file '1.mp4'`nfile '2.mp4'`nfile '3.mp4'" | Set-Content $list -Encoding ASCII
    ffmpeg -loglevel error -y -f concat -safe 0 -i $list -c:v libx264 -pix_fmt yuv420p -crf 18 -movflags +faststart $Out
    if ($LASTEXITCODE -ne 0) { throw "ffmpeg concat failed" }
    Write-Host "Wrote $Out"
}
finally { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }
