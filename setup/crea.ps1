# Crea uscita\Zanmato-Setup-<versione>.exe e la sua impronta. Prima servono compila.ps1 e setup\prepara.ps1.
param([string]$Iscc = '')
$ErrorActionPreference = 'Stop'
$qui = Split-Path -Parent $MyInvocation.MyCommand.Path; $radice = Split-Path -Parent $qui
if (-not $Iscc) { $Iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe" | Where-Object { Test-Path $_ } | Select-Object -First 1 }
if (-not $Iscc) { throw 'Manca Inno Setup 6.7 o successivo: https://jrsoftware.org/isdl.php' }
# impronte uguali nei due posti: componenti.json e lo script del setup
$voci = Get-Content "$qui\componenti.json" -Raw -Encoding UTF8 | ConvertFrom-Json; $iss = Get-Content "$qui\Zanmato.iss" -Raw -Encoding UTF8
foreach ($c in 'cuda', 'cudart') { if (-not $iss.Contains($voci.$c.sha256)) { throw "L'impronta di $c in Zanmato.iss non è quella di componenti.json" } }
$versione = (Get-Item "$radice\Zanmato.exe").VersionInfo.ProductVersion
& $Iscc '/Qp' "/DVersione=$versione" "$qui\Zanmato.iss"; if ($LASTEXITCODE) { throw 'Setup non creato' }
$f = Get-Item "$radice\uscita\Zanmato-Setup-$versione.exe"
$h = (Get-FileHash $f.FullName -Algorithm SHA256).Hash.ToLower(); [IO.File]::WriteAllText("$radice\uscita\SHA256SUMS.txt", "$h  $($f.Name)`n")
'{0}: {1:N1} MB, sha256 {2}' -f $f.Name, ($f.Length / 1MB), $h
