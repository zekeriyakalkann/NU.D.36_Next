<#
Lab 12 (Hafta 12): oyun testinin kayitlarini toplar ve cozer.
1. Oyunun bu bilgisayardaki kayitlarini OyunTesti\kayitlar klasorune kopyalar (asillari yerinde kalir).
   Baska bilgisayarda oynayan varsa onun .csv dosyasini elle ayni klasore koy.
2. Unity ile haritayi ve tablolari cikarir: OyunTesti\sonuc\sonuc.html, vurulma_haritasi.png.
Kullanim:  powershell -ExecutionPolicy Bypass -File Tools\Denge\kayitlari_topla.ps1 [-YalnizKopyala]
Unity editoru kapali olmali.
#>
param([switch]$YalnizKopyala)
$ErrorActionPreference = 'Stop'
$ws = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$kaynak = Join-Path $env:USERPROFILE 'AppData\LocalLow\DefaultCompany\NU.D.36_Unity\Kayitlar'
$hedef = Join-Path $ws 'OyunTesti\kayitlar'
$sonuc = Join-Path $ws 'OyunTesti\sonuc'
New-Item -ItemType Directory -Force $hedef | Out-Null
if (Test-Path $kaynak) {
    $d = @(Get-ChildItem $kaynak -Filter *.csv)
    $d | Copy-Item -Destination $hedef -Force
    "Kopyalanan kayit: $($d.Count)"
} else { "Bu bilgisayarda oyun kaydi yok: $kaynak" }
$hepsi = @(Get-ChildItem $hedef -Filter *.csv -Recurse)
"OyunTesti\kayitlar icindeki kayit: $($hepsi.Count)"
if ($YalnizKopyala) { exit 0 }
if ($hepsi.Count -eq 0) { 'Cozulecek kayit yok.'; exit 1 }
if (Get-Process Unity -ErrorAction SilentlyContinue) { 'Unity acik. Kapatip yeniden calistir.'; exit 1 }
$surum = ((Get-Content (Join-Path $ws 'NU.D.36_Unity\ProjectSettings\ProjectVersion.txt'))[0] -split ': ')[1]
$unity = "C:\Program Files\Unity\Hub\Editor\$surum\Editor\Unity.exe"
$log = Join-Path $ws 'Logs\lab12\cozumleme.log'
New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null
'Cozuluyor...'
$p = Start-Process $unity -Wait -PassThru -ArgumentList '-batchmode', '-quit', '-projectPath', "`"$ws\NU.D.36_Unity`"", '-logFile', "`"$log`"",
    '-executeMethod', 'NU36.Editor.Lab12Cozumleme.Calistir', '-nu36Kayitlar', "`"$hedef`"", '-nu36Sonuc', "`"$sonuc`""
if ($p.ExitCode -ne 0) { "Cozulemedi, kayit: $log"; exit 1 }
"Bitti: $sonuc\sonuc.html"
Start-Process "$sonuc\sonuc.html"
