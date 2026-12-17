# Il modello voce che Zanmato propone esiste ancora su Hugging Face, con la stessa misura e la stessa impronta? Non scarica nulla.
$ErrorActionPreference = 'Stop'
$src = Get-Content -Raw -Encoding UTF8 (Join-Path (Split-Path -Parent $PSScriptRoot) 'src\Ascolto.cs')
$rev = [regex]::Match($src, 'const string Rev = "([0-9a-f]{40})"').Groups[1].Value
$base = [regex]::Match($src, '"(https://huggingface\.co/[^"]+/resolve/)" \+ Rev').Groups[1].Value
$file = [regex]::Matches($src, 'File1\("([^"]+)", (\d+), "([0-9a-f]{64})"\)')
if (-not $rev -or -not $base -or $file.Count -ne 2) { throw 'Non trovo i dati del modello voce in Ascolto.cs' }
foreach ($f in $file) {
    $url = $base + $rev + '/' + $f.Groups[1].Value
    $q = [Net.HttpWebRequest]::Create($url); $q.Method = 'HEAD'; $q.AllowAutoRedirect = $false; $q.UserAgent = 'Zanmato-CI'
    try { $r = $q.GetResponse() } catch [Net.WebException] { $r = $_.Exception.Response; if (-not $r) { throw } }
    $misura = $r.Headers['X-Linked-Size']; $impronta = ($r.Headers['X-Linked-ETag'] -replace '"', ''); $r.Close()
    if ($misura -ne $f.Groups[2].Value -or $impronta -ne $f.Groups[3].Value) { throw "$($f.Groups[1].Value): su Hugging Face misura $misura e impronta $impronta, diverse da quelle del programma" }
    Write-Host "OK $($f.Groups[1].Value): $misura byte, impronta uguale"
}
