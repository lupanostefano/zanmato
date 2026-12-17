# Nessun accesso alla rete o alle configurazioni utente.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path ([IO.Path]::GetTempPath()) ("zanmato-hub-" + [guid]::NewGuid().ToString('N') + ".exe")
try {
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /r:System.Web.Extensions.dll /platform:x64 /nowarn:1701,1702 /main:ProvaHub "/lib:$root\lib" /r:Microsoft.Web.WebView2.Core.dll /r:Microsoft.Web.WebView2.WinForms.dll /r:Microsoft.CSharp.dll "/out:$exe" "$root\src\*.cs" "$PSScriptRoot\hub.cs"
    if ($LASTEXITCODE) { throw 'Compilazione non riuscita' }
    & $exe
    if ($LASTEXITCODE) { throw 'Prova non riuscita' }
} finally {
    if (Test-Path -LiteralPath $exe) { Remove-Item -LiteralPath $exe }
}
