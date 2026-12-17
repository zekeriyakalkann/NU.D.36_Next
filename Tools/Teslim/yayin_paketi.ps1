# Lab 13: puts the release note and the credits next to the release build and makes the zip.
# Run after NU36.Editor.BuildCommands.BuildYayin. It never replaces an existing zip unless -Yenile is given.
param([switch]$Yenile)
$ErrorActionPreference = 'Stop'
$kok = (Resolve-Path "$PSScriptRoot\..\..").Path
$surum = (Select-String "$kok\NU.D.36_Unity\ProjectSettings\ProjectSettings.asset" -Pattern '^\s+bundleVersion: (\S+)').Matches[0].Groups[1].Value
$ad = "NU.D.36_${surum}_Windows"
$paket = "$kok\Builds\Yayin\$ad"
if (-not (Test-Path "$paket\NU.D.36.exe")) { throw "Derleme yok: $paket" }
$not = Get-Content "$kok\Documentation\SURUM_NOTU.md" -Raw -Encoding UTF8
if ($not -notmatch [regex]::Escape($surum)) { throw "SURUM_NOTU.md $surum surumunu anlatmiyor." }
$utf8 = New-Object System.Text.UTF8Encoding($true)
function ConvertTo-Duz([string]$m) { (($m -replace '(?m)^#+ ', '' -replace '\*\*|`', '') -replace "`r?`n", "`r`n") }
[IO.File]::WriteAllText("$paket\SURUM_NOTU.txt", (ConvertTo-Duz $not), $utf8)
[IO.File]::WriteAllText("$paket\KUNYE.txt", (ConvertTo-Duz (Get-Content "$kok\NU.D.36_Unity\Assets\VARLIKLAR.md" -Raw -Encoding UTF8)), $utf8)
$zip = "$kok\Builds\Yayin\$ad.zip"
if ((Test-Path $zip) -and -not $Yenile) { throw "Zip zaten var: $zip (yenilemek icin -Yenile)" }
# Unity's debug-only folders ("..._DoNotShip") stay out.
$dosyalar = Get-ChildItem $paket | Where-Object { $_.Name -notmatch 'DoNotShip|DontShip' }
$gecici = Join-Path ([IO.Path]::GetTempPath()) ("nud36_" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory "$gecici\$ad" | Out-Null
$dosyalar | Copy-Item -Destination "$gecici\$ad" -Recurse
if (Test-Path $zip) { Remove-Item $zip }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory("$gecici\$ad", $zip, 'Optimal', $true)
Remove-Item $gecici -Recurse -Force
"{0}: {1:N1} MB" -f $zip, ((Get-Item $zip).Length / 1MB)
