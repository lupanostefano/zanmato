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
Get-Aperto | Stop-Process -Force

# da solo: con una versione finta in arrivo Zanmato si prepara; poi gliela metto io, e deve riaprirsi anche se Windows non lo fa
$sdk = Split-Path $firma; $u = Join-Path (Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)) 'uscita'; $m = "$u\negozio\AppxManifest.xml"; $terzo = "$env:RUNNER_TEMP\dopo.msix"
$dopo = '{0}.{1}.{2}.0' -f ([version]$ora.Version).Major, ([version]$ora.Version).Minor, (([version]$ora.Version).Build + 1)
[IO.File]::WriteAllText($m, [IO.File]::ReadAllText($m).Replace("Version=`"$($ora.Version)`"", "Version=`"$dopo`""))
& "$sdk\makeappx.exe" pack /d "$u\negozio" /p $terzo /o | Select-Object -Last 1; if ($LASTEXITCODE) { throw 'makeappx' }
& $firma sign /fd SHA256 /sha1 $c.Thumbprint $terzo; if ($LASTEXITCODE) { throw 'signtool' }
Set-Content "$env:RUNNER_TEMP\avvia.cmd" "@set ZANMATO_PROVA_NOVITA=store`r`n@start `"`" `"$($ora.InstallLocation)\Zanmato.exe`" --silenzioso" -Encoding ASCII
Invoke-CommandInDesktopPackage -PackageFamilyName $ora.PackageFamilyName -AppId Zanmato -Command cmd.exe -Args "/c `"$env:RUNNER_TEMP\avvia.cmd`""
$segno = Join-Path (Split-Path $ricordi) 'riaperto.txt'; for ($i = 0; $i -lt 90 -and -not (Test-Path $segno); $i++) { Start-Sleep 1 }
if (-not (Test-Path $segno)) { throw 'Zanmato non ha provato ad aggiornarsi da solo' }
Start-Sleep 5; Add-AppxPackage $terzo -ForceTargetApplicationShutdown; $fine = Get-AppxPackage $nome
for ($i = 0; $i -lt 90 -and -not (Get-Aperto); $i++) { Start-Sleep 1 }
Write-Host "Da solo: $($fine.Version), riaperto dopo $i secondi: $([bool](Get-Aperto))"
if ($fine.Version -ne $dopo -or -not (Get-Aperto)) { throw 'Zanmato non si riapre dopo un aggiornamento fatto da solo' }
Start-Sleep 10; if (Test-Path $segno) { throw 'Riaperto, ma non sa di esserlo dopo un aggiornamento' }
if (@(Get-Aperto).Count -ne 1) { throw 'Aperto più di una volta' }
Get-Aperto | Stop-Process -Force; Remove-AppxPackage $fine.PackageFullName
