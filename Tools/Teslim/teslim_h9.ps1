<#
  Hafta 9 (Lab 9, Bölüm 5 · Kartal Geçidi) teslim paketi: <ZipAdi>.zip
  Hafta 8 betiğinin (teslim_h8.ps1) uyarlaması. Farklar: sahneler AnaMenu + Bölüm 4 + Bölüm 5; zip adı parametre; video yok
  (Hafta 9 föyünde istenmedi); kayıtlar Logs\lab9\ altına.

  Proje birikimli (Lab 2–9 aynı projede), bu yüzden çalışma alanından hiçbir şey silinmez. Betik:
    1. Unity'ye üç sahnenin ihtiyaç listesini yazdırır (bağımlılıklar, bütün scriptler, render ayarları, girdi eylemleri,
       VARLIKLAR.md; NU36.Editor.TeslimKopyasi.Listele -teslimSahneler);
    2. yalnız bunları .meta dosyalarıyla birlikte ayrı bir kopyaya taşır (+ Packages, ProjectSettings);
    3. kopyayı Unity'de açar: build listesini üç sahneye indirir, kopuk referans arar, build alır (TeslimKopyasi.Dogrula);
    4. Assets, Packages, ProjectSettings ile zip'i yazar.

  Kullanım (çalışma alanının kökünden, Unity Editor kapalıyken):
    powershell -ExecutionPolicy Bypass -File Tools\Teslim\teslim_h9.ps1 -ZipAdi 12345_Ad_Soyad_Lab -Hedef "C:\klasor"
  Seçenekler: -BuildYok (doğrulama build'ini atla), -KopyayiSakla (%TEMP%\nu36_h9 çalışma kopyasını silme).
  Var olan bir zip'in üzerine yazmaz. Asıl projeyi değiştirmez (yalnız okur; Logs\lab9\ altına kayıt yazar).
#>
param(
    [Parameter(Mandatory = $true)][string]$ZipAdi,
    [string]$Hedef = "",
    [switch]$BuildYok,
    [switch]$KopyayiSakla
)
$ErrorActionPreference = "Stop"
$kok = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$proje = Join-Path $kok "NU.D.36_Unity"
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Unity.exe"
$kayit = Join-Path $kok "Logs\lab9"
$ad = $ZipAdi -replace '\.zip$', ''
$sahneler = "Assets/Scenes/AnaMenu.unity;Assets/Scenes/Bolum4_KursunDaglari.unity;Assets/Scenes/Bolum5_KartalGecidi.unity"
$teslim = if ($Hedef -ne "") { $Hedef } else { Join-Path $kok "Teslim" }
$zip = Join-Path $teslim "$ad.zip"
# Short path: Unity unpacks the packages under Library\PackageCache; a long path breaks Windows' 260-character limit.
$calisma = Join-Path ([System.IO.Path]::GetTempPath()) "nu36_h9"
$kopya = Join-Path $calisma "P"

if (-not (Test-Path $unity)) { throw "Unity bulunamadı: $unity" }
if (Get-Process | Where-Object { $_.Path -like '*Editor\Unity.exe' }) { throw "Unity Editor açık: önce kapat." }
if (Test-Path $zip) { throw "$zip zaten var; üzerine yazılmadı (önce sil ya da başka ad ver)." }
if (Test-Path $calisma) { Remove-Item -Recurse -Force $calisma }
New-Item -ItemType Directory -Force $kayit, $kopya | Out-Null

function Unity([string]$projeYolu, [string]$log, [string[]]$ek) {
    $a = @('-batchmode', '-projectPath', "`"$projeYolu`"", '-logFile', "`"$log`"") + $ek
    $p = Start-Process $unity -Wait -NoNewWindow -PassThru -ArgumentList $a
    return $p.ExitCode
}

# 1. List
$liste = Join-Path $kayit "teslim_listesi.txt"
$taban = Join-Path $kayit "teslim_taban_guid.txt"
Write-Host "1/4 Liste yazılıyor..."
$k = Unity $proje (Join-Path $kayit "teslim_listele.log") @('-executeMethod', 'NU36.Editor.TeslimKopyasi.Listele', '-teslimSahneler', "`"$sahneler`"", '-teslimListe', "`"$liste`"", '-teslimTaban', "`"$taban`"")
if ($k -ne 0 -or -not (Test-Path $liste)) { throw "Liste yazılamadı (Logs\lab9\teslim_listele.log)." }
$dosyalar = Get-Content $liste -Encoding UTF8 | Where-Object { $_ -ne "" }

# 2. Copy (files + their .meta + the .meta of every folder on the way)
Write-Host "2/4 $($dosyalar.Count) dosya kopyalanıyor..."
$klasorler = New-Object System.Collections.Generic.HashSet[string]
foreach ($d in $dosyalar) {
    $kaynak = Join-Path $proje $d
    $hedefDosya = Join-Path $kopya $d
    New-Item -ItemType Directory -Force (Split-Path -Parent $hedefDosya) | Out-Null
    Copy-Item -LiteralPath $kaynak -Destination $hedefDosya
    if (Test-Path -LiteralPath "$kaynak.meta") { Copy-Item -LiteralPath "$kaynak.meta" -Destination "$hedefDosya.meta" }
    $u = Split-Path -Parent $d
    while ($u -and $u -ne "Assets") { [void]$klasorler.Add($u); $u = Split-Path -Parent $u }
}
foreach ($u in $klasorler) {
    $m = Join-Path $proje "$u.meta"
    if (Test-Path -LiteralPath $m) { Copy-Item -LiteralPath $m -Destination (Join-Path $kopya "$u.meta") }
}
foreach ($k2 in "Packages", "ProjectSettings") { Copy-Item -Recurse (Join-Path $proje $k2) (Join-Path $kopya $k2) }

# 3. Verify in the copy
Write-Host "3/4 Kopya Unity'de doğrulanıyor (derleme, kopuk referans$(if (-not $BuildYok) {', build'}))..."
$ek = @('-executeMethod', 'NU36.Editor.TeslimKopyasi.Dogrula', '-teslimSahneler', "`"$sahneler`"", '-teslimTaban', "`"$taban`"")
if (-not $BuildYok) { $ek += @('-teslimBuild', "`"$(Join-Path $calisma 'Build\NU.D.36.exe')`"") }
$k = Unity $kopya (Join-Path $kayit "teslim_dogrula.log") $ek
$rapor = Join-Path $kopya "teslim_dogrulama.txt"
if (Test-Path $rapor) { Copy-Item $rapor (Join-Path $kayit "teslim_dogrulama.txt") -Force; Get-Content $rapor -Encoding UTF8 | ForEach-Object { Write-Host "    $_" } }
if ($k -ne 0) { throw "Kopya doğrulanamadı (Logs\lab9\teslim_dogrula.log, teslim_dogrulama.txt). Zip yazılmadı." }

# 4. Zip
Write-Host "4/4 Zip yazılıyor..."
$paket = Join-Path $calisma "paket"
New-Item -ItemType Directory -Force $paket | Out-Null
foreach ($k3 in "Assets", "Packages", "ProjectSettings") { Copy-Item -Recurse (Join-Path $kopya $k3) (Join-Path $paket $k3) }
New-Item -ItemType Directory -Force $teslim | Out-Null
Compress-Archive -Path (Join-Path $paket "*") -DestinationPath $zip
if (-not $KopyayiSakla) { Remove-Item -Recurse -Force $calisma }
$boy = [Math]::Round((Get-Item $zip).Length / 1MB, 1)
Write-Host "Hazır: $zip ($boy MB)"
