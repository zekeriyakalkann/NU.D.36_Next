# Lab 13: cuts the recorded play to 1-2 minutes and makes a small 1080p mp4 (H.264 + sound). The recording is not changed.
# powershell -ExecutionPolicy Bypass -File Tools\Teslim\video_hazirla.ps1 -Girdi "C:\...\kayit.mp4" -Baslangic 0:05 -Bitis 1:45
param([Parameter(Mandatory)][string]$Girdi, [string]$Baslangic = '0:00', [string]$Bitis = '', [string]$Cikti = '')
$ErrorActionPreference = 'Stop'
$kok = (Resolve-Path "$PSScriptRoot\..\..").Path
if (-not $Cikti) { $Cikti = "$kok\Builds\Yayin\oynanis_1.0.0.mp4" }
if (-not (Test-Path -LiteralPath $Girdi)) { throw "Kayit bulunamadi: $Girdi" }
if (Test-Path -LiteralPath $Cikti) { throw "Bu dosya zaten var, uzerine yazmiyorum: $Cikti" }
function Find-Arac([string]$ad) {
    $k = Get-Command $ad -ErrorAction SilentlyContinue
    if ($k) { return $k.Source }
    $f = Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages\Gyan.FFmpeg*" -Recurse -Filter "$ad.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $f) { throw "$ad bulunamadi." }
    $f.FullName
}
function ConvertTo-Saniye([string]$s) { $t = 0.0; foreach ($p in $s.Split(':')) { $t = $t * 60 + [double]::Parse($p, [Globalization.CultureInfo]::InvariantCulture) }; $t }
$ffmpeg = Find-Arac 'ffmpeg'; $ffprobe = Find-Arac 'ffprobe'
$tam = [double]::Parse((& $ffprobe -v error -show_entries format=duration -of csv=p=0 $Girdi), [Globalization.CultureInfo]::InvariantCulture)
$bas = ConvertTo-Saniye $Baslangic
$son = if ($Bitis) { [Math]::Min((ConvertTo-Saniye $Bitis), $tam) } else { $tam }
$sure = $son - $bas
if ($sure -lt 60 -or $sure -gt 120) { throw ("Kesit {0:N0} saniye; foy 60-120 saniye istiyor. Kayit {1:N0} saniye." -f $sure, $tam) }
New-Item -ItemType Directory -Force (Split-Path $Cikti) | Out-Null
$c = [Globalization.CultureInfo]::InvariantCulture
& $ffmpeg -v error -ss $bas.ToString($c) -i $Girdi -t $sure.ToString($c) -vf "scale=1920:1080:force_original_aspect_ratio=decrease,pad=1920:1080:(ow-iw)/2:(oh-ih)/2,fps=30,format=yuv420p" -c:v libx264 -crf 21 -preset medium -c:a aac -b:a 160k -movflags +faststart $Cikti
if ($LASTEXITCODE -ne 0) { throw "ffmpeg hata verdi ($LASTEXITCODE)." }
"{0}: {1:N0} s, {2:N1} MB" -f $Cikti, $sure, ((Get-Item $Cikti).Length / 1MB)
