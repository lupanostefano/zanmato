# Il ponte e le ricette di Claude Code, Codex, Copilot CLI e Pi, con un motore e programmi finti.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dir = Join-Path ([IO.Path]::GetTempPath()) ('zanmato-ponte-' + [guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory $dir)
try {
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /platform:x64 /nowarn:1701,1702 /main:ProvaPonte /r:System.Web.Extensions.dll "/lib:$root\lib" /r:Microsoft.Web.WebView2.Core.dll /r:Microsoft.Web.WebView2.WinForms.dll /r:Microsoft.CSharp.dll "/out:$dir\ponte.exe" "$root\src\*.cs" "$PSScriptRoot\ponte.cs"
    if ($LASTEXITCODE) { throw 'Compilazione non riuscita' }
    Copy-Item "$root\agganci" $dir -Recurse
    [Console]::OutputEncoding = [Text.Encoding]::UTF8
    & "$dir\ponte.exe" "$dir\dati"
    if ($LASTEXITCODE) { if (Test-Path "$dir\dati\errori.txt") { Get-Content "$dir\dati\errori.txt" -TotalCount 20 }; throw 'Prova non riuscita' }
} finally {
    Start-Sleep -Milliseconds 300; Remove-Item -LiteralPath $dir -Recurse -Force -ErrorAction SilentlyContinue
}
