# Ricrea "Zanmato.exe" dal codice in src. Usa solo il compilatore già dentro Windows.
$ErrorActionPreference = 'Stop'
$qui = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$exe = Join-Path $qui 'Zanmato.exe'
$ico = Join-Path $qui 'src\icona.ico'
$comuni = @('/nologo', '/optimize+', '/platform:x64', '/codepage:65001', '/nowarn:1701,1702',
    "/lib:$qui\lib", '/r:Microsoft.Web.WebView2.Core.dll', '/r:Microsoft.Web.WebView2.WinForms.dll',
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll',
    '/r:System.Web.Extensions.dll', '/r:Microsoft.CSharp.dll')
$sorgenti = Get-ChildItem (Join-Path $qui 'src\*.cs') | ForEach-Object { $_.FullName }

& $csc @comuni /target:winexe "/win32icon:$ico" "/win32manifest:$qui\src\app.manifest" "/out:$exe" $sorgenti
if ($LASTEXITCODE) { throw 'Compilazione non riuscita' }
Write-Host "Fatto: $exe"
