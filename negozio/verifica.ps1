# Solo su una macchina di prova: firma una copia del pacchetto con un certificato finto, la fa controllare dal Windows App Certification Kit.
$ErrorActionPreference = 'Stop'
if (-not $env:GITHUB_ACTIONS) { throw 'Aggiunge un certificato di prova a Windows: si usa solo nel CI' }
$u = Join-Path (Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)) 'uscita'; $sdk = "${env:ProgramFiles(x86)}\Windows Kits\10"
$msix = (Get-Item "$u\Zanmato-*.msix").FullName; $copia = "$env:RUNNER_TEMP\prova.msix"; Copy-Item $msix $copia
$c = New-SelfSignedCertificate -Type Custom -Subject 'CN=5D37776B-7FD8-4952-8F23-6A044902DAFD' -KeyUsage DigitalSignature -CertStoreLocation Cert:\CurrentUser\My -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
[void](Export-Certificate -Cert $c -FilePath "$env:RUNNER_TEMP\prova.cer"); [void](Import-Certificate -FilePath "$env:RUNNER_TEMP\prova.cer" -CertStoreLocation Cert:\LocalMachine\TrustedPeople)
$firma = (Get-ChildItem "$sdk\bin\*\x64\signtool.exe" | Sort-Object FullName | Select-Object -Last 1).FullName; & $firma sign /fd SHA256 /sha1 $c.Thumbprint $copia; if ($LASTEXITCODE) { throw 'signtool' }
$wack = "$sdk\App Certification Kit\appcert.exe"; & $wack reset | Out-Null; & $wack test -appxpackagepath $copia -reportoutputpath "$u\wack.xml" | Select-Object -Last 3
[xml]$r = Get-Content "$u\wack.xml"
foreach ($t in $r.SelectNodes('//TEST')) { $e = $t.SelectSingleNode('RESULT').InnerText; if ($e -ne 'PASS') { "$e  $($t.NAME) (facoltativa: $($t.OPTIONAL))"; $t.SelectNodes('.//MESSAGE') | Select-Object -First 8 | ForEach-Object { "      $($_.TEXT)" } } }
"Esito: $($r.REPORT.OVERALL_RESULT)"; if ($r.REPORT.OVERALL_RESULT -eq 'FAIL') { exit 1 }
& "$(Split-Path -Parent $MyInvocation.MyCommand.Path)\prova.ps1" -Msix $copia; exit $LASTEXITCODE      # installato davvero, in WindowsApps
