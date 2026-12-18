# Scarica i componenti del setup (versioni e impronte in componenti.json) e li mette pronti in setup\pronto.
# Con -Cuda prepara anche il motore NVIDIA: il setup lo scarica da solo, il pacchetto dello Store lo porta con sé.
param([switch]$Cuda)
$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'
$qui = Split-Path -Parent $MyInvocation.MyCommand.Path
$cache = "$qui\cache"; $pronto = "$qui\pronto"
[void](New-Item -ItemType Directory -Force $cache, $pronto)
$voci = Get-Content "$qui\componenti.json" -Raw -Encoding UTF8 | ConvertFrom-Json
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Get-Componente([string]$nome) {
    $v = $voci.$nome; $f = Join-Path $cache (Split-Path $v.url -Leaf)
    if (-not (Test-Path $f)) { Write-Host "Scarico $($v.nome)"; & curl.exe -fsSL --retry 5 -o "$f.parte" $v.url; if ($LASTEXITCODE) { throw "Non scaricato: $($v.url)" }; Move-Item "$f.parte" $f }
    if ((Get-FileHash $f -Algorithm SHA256).Hash -ne $v.sha256) { Remove-Item $f; throw "Impronta diversa: $($v.nome)" }
    $f
}
# Estrae le voci scelte. $scegli riceve il percorso nello zip e restituisce dove metterla, vuoto = salta.
function Expand-Scelte([string]$zip, [string]$dove, [scriptblock]$scegli) {
    $z = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        foreach ($e in $z.Entries) {
            if ($e.FullName.EndsWith('/')) { continue }
            $n = & $scegli $e.FullName; if (-not $n) { continue }
            $a = [IO.Path]::GetFullPath((Join-Path $dove $n)); if (-not $a.StartsWith([IO.Path]::GetFullPath($dove) + '\')) { throw "Percorso non valido: $n" }
            [void](New-Item -ItemType Directory -Force (Split-Path $a)); [IO.Compression.ZipFileExtensions]::ExtractToFile($e, $a, $true)
        }
    } finally { $z.Dispose() }
}
function Clear-Cartella([string]$d) { if (Test-Path $d) { Remove-Item $d -Recurse -Force }; [void](New-Item -ItemType Directory -Force $d) }

# llama.cpp: solo il server e chi misura la memoria, con le loro librerie
$serve = { param($n) if ($n -match '(^|/)(llama-server[^/]*|llama-fit-params[^/]*|llama(-common)?\.dll|ggml[^/]*\.dll|mtmd\.dll|libomp[^/]*|LICENSE[^/]*)$') { Split-Path $n -Leaf } }
# le tre librerie Visual C++ accanto al programma: su un Windows appena installato mancano
$redist = Get-ChildItem "${env:ProgramFiles}\Microsoft Visual Studio", "${env:ProgramFiles(x86)}\Microsoft Visual Studio" -Directory -ErrorAction SilentlyContinue |
    ForEach-Object { Get-ChildItem "$($_.FullName)\*\VC\Redist\MSVC\*\x64\Microsoft.VC14*.CRT" -Directory -ErrorAction SilentlyContinue } | Sort-Object FullName | Select-Object -Last 1 -ExpandProperty FullName
if (-not $redist) { $redist = "$env:windir\System32" }
Clear-Cartella "$pronto\vcrt"
foreach ($n in 'msvcp140.dll', 'vcruntime140.dll', 'vcruntime140_1.dll') { Copy-Item "$redist\$n" "$pronto\vcrt" }

Clear-Cartella "$pronto\motore\vulkan"; Expand-Scelte (Get-Componente vulkan) "$pronto\motore\vulkan" $serve; Copy-Item "$pronto\vcrt\*" "$pronto\motore\vulkan"
if ($Cuda) { Clear-Cartella "$pronto\motore\cuda"; foreach ($c in 'cuda', 'cudart') { Expand-Scelte (Get-Componente $c) "$pronto\motore\cuda" { param($n) if ($n -match 'cu[a-zA-Z]+64_\d+\.dll$') { Split-Path $n -Leaf } else { & $serve $n } } }; Copy-Item "$pronto\vcrt\*" "$pronto\motore\cuda" }

Clear-Cartella "$pronto\ffmpeg"
Expand-Scelte (Get-Componente ffmpeg) "$pronto\ffmpeg" { param($n) if ($n -match '/bin/(ffmpeg\.exe|ffprobe\.exe|[^/]+\.dll)$' -or $n -match '^[^/]+/LICENSE[^/]*$') { Split-Path $n -Leaf } }

Clear-Cartella "$pronto\node"
Expand-Scelte (Get-Componente node) "$pronto\node" { param($n) $r = $n -replace '^[^/]+/', ''; if ($r -match '^(node\.exe|npm(\.cmd)?|npx(\.cmd)?|LICENSE|node_modules/npm/.+)$' -and $r -notmatch '^node_modules/npm/(docs|man)/') { $r } }

# il programmino di Microsoft che installa WebView2, per i PC dove manca: cambia spesso, quindi controllo la firma e non l'impronta
$w = "$pronto\MicrosoftEdgeWebview2Setup.exe"; & curl.exe -fsSL --retry 5 -o $w 'https://go.microsoft.com/fwlink/p/?LinkId=2124703'
$s = Get-AuthenticodeSignature $w; if ($s.Status -ne 'Valid' -or $s.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation') { Remove-Item $w; throw 'WebView2: firma non valida' }

foreach ($d in Get-ChildItem $pronto -Directory) { '{0,-10} {1,7:N1} MB' -f $d.Name, ((Get-ChildItem $d.FullName -Recurse -File | Measure-Object Length -Sum).Sum / 1MB) }
