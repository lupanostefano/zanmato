# Solo su una macchina di prova, dopo verifica.ps1: installa il pacchetto di prima, lo apre e mette sopra quello nuovo mentre è aperto, come fa lo Store.
param([Parameter(Mandatory = $true)][string]$Prima)
$ErrorActionPreference = 'Stop'
if (-not $env:GITHUB_ACTIONS) { throw 'Installa un pacchetto firmato per prova: si usa solo nel CI' }
$nome = 'HikariHasegawa.Zanmato'; $vecchio = "$env:RUNNER_TEMP\prima.msix"; Copy-Item (Get-Item $Prima).FullName $vecchio
$c = Get-ChildItem Cert:\CurrentUser\My | Where-Object Subject -eq 'CN=5D37776B-7FD8-4952-8F23-6A044902DAFD' | Select-Object -First 1
$firma = (Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe" | Sort-Object FullName | Select-Object -Last 1).FullName; & $firma sign /fd SHA256 /sha1 $c.Thumbprint $vecchio; if ($LASTEXITCODE) { throw 'signtool' }
Add-AppxPackage $vecchio; $k = Get-AppxPackage $nome; $dati = "$env:LOCALAPPDATA\Packages\$($k.PackageFamilyName)\LocalState"
function Get-Aperto { $k = Get-AppxPackage $nome; Get-Process Zanmato -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$($k.InstallLocation)\*" } }
Start-Process explorer.exe "shell:AppsFolder\$($k.PackageFamilyName)!Zanmato"
for ($i = 0; $i -lt 60 -and -not (Get-ChildItem $dati -Recurse -Filter aggiornamenti.json -ErrorAction SilentlyContinue); $i++) { Start-Sleep 1 }
$ricordi = (Get-ChildItem $dati -Recurse -Filter aggiornamenti.json | Select-Object -First 1).FullName; Set-Content (Join-Path (Split-Path $ricordi) 'prova.txt') 'resta'
Write-Host "Aperto: $($k.Version), $(Get-Content $ricordi)"
Start-Sleep 70      # Windows riapre solo un programma aperto da almeno un minuto
Add-AppxPackage "$env:RUNNER_TEMP\prova.msix" -ForceTargetApplicationShutdown
$ora = Get-AppxPackage $nome; Write-Host "Ora: $($ora.Version)"; if ($ora.Version -eq $k.Version) { throw 'La versione non è cambiata' }
for ($i = 0; $i -lt 60 -and -not (Get-Aperto); $i++) { Start-Sleep 1 }
$riaperto = [bool](Get-Aperto); Write-Host "Riaperto da Windows: $riaperto"
if (-not $riaperto) { Start-Process explorer.exe "shell:AppsFolder\$($ora.PackageFamilyName)!Zanmato" }
$attesa = '{0}.{1}.{2}' -f ([version]$ora.Version).Major, ([version]$ora.Version).Minor, ([version]$ora.Version).Build
for ($i = 0; $i -lt 60 -and (Get-Content $ricordi -Raw) -notmatch [regex]::Escape($attesa); $i++) { Start-Sleep 1 }
Write-Host "Dopo: $(Get-Content $ricordi)"; if ((Get-Content $ricordi -Raw) -notmatch [regex]::Escape($attesa)) { throw 'La versione nuova non parte con i dati di prima' }
if (-not (Test-Path (Join-Path (Split-Path $ricordi) 'prova.txt'))) { throw 'I dati di prima sono spariti' }
Get-Aperto | Stop-Process -Force; Remove-AppxPackage $ora.PackageFullName
if (-not $riaperto) { throw 'Windows non ha riaperto Zanmato dopo aver cambiato versione' }
