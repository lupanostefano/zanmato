# Guasti rari di llama.cpp, con un motore finto: risposte saltate, rilettura rifiutata, misura che fallisce, annullamento.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dir = Join-Path ([IO.Path]::GetTempPath()) ('zanmato-banco-' + [guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory $dir)
try {
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /platform:x64 /nowarn:1701,1702 /main:Banco /r:System.Web.Extensions.dll "/lib:$root\lib" /r:Microsoft.Web.WebView2.Core.dll /r:Microsoft.Web.WebView2.WinForms.dll /r:Microsoft.CSharp.dll "/out:$dir\banco.exe" "$root\src\*.cs" "$PSScriptRoot\banco.cs"
    if ($LASTEXITCODE) { throw 'Compilazione non riuscita' }
    [Console]::OutputEncoding = [Text.Encoding]::UTF8
    & "$dir\banco.exe" "$dir\dati"
    if ($LASTEXITCODE) { if (Test-Path "$dir\dati\errori.txt") { Get-Content "$dir\dati\errori.txt" -TotalCount 20 }; throw 'Prova non riuscita' }
} finally {
    Get-Process llama-server -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$dir*" } | Stop-Process -Force
    Start-Sleep -Milliseconds 300; Remove-Item -LiteralPath $dir -Recurse -Force -ErrorAction SilentlyContinue
}
