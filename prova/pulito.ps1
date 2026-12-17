# Dentro un contenitore Windows vuoto: niente Visual C++, niente scheda video, niente Edge. Il motore deve partire lo stesso.
param([string]$Setup)
$ErrorActionPreference = 'Stop'
foreach ($d in 'msvcp140.dll', 'vcruntime140_1.dll') { Write-Host "$d in Windows: $(Test-Path "$env:windir\System32\$d")" }
$p = Start-Process $Setup '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/DIR=C:\Zanmato', '/COMPONENTS="ffmpeg,node"', '/LOG=C:\setup.log' -PassThru -Wait
if ($p.ExitCode) { Get-Content C:\setup.log -Tail 40; throw "setup: uscita $($p.ExitCode)" }
Set-Content C:\models.ini "version = 1`r`n"
$s = Start-Process C:\Zanmato\motore\vulkan\llama-server.exe '--host 127.0.0.1 --port 8099 --models-preset C:\models.ini --models-max 1' -PassThru -RedirectStandardOutput C:\o.log -RedirectStandardError C:\e.log
for ($i = 0; $i -lt 60; $i++) { Start-Sleep 1; try { $r = (Invoke-WebRequest http://127.0.0.1:8099/health -UseBasicParsing).StatusCode; break } catch { if ($s.HasExited) { Get-Content C:\e.log; throw "llama.cpp si è chiuso: $($s.ExitCode)" } } }
if ($r -ne 200) { Get-Content C:\e.log; throw 'llama.cpp non risponde' }
Write-Host '  OK  llama.cpp risponde su un Windows senza Visual C++'; Stop-Process $s
& C:\Zanmato\ffmpeg\ffmpeg.exe -v error -f lavfi -i color=red:s=64x64 -frames:v 1 C:\x.png; if ($LASTEXITCODE -or -not (Test-Path C:\x.png)) { throw 'ffmpeg non va' }
Write-Host "  OK  ffmpeg; Node.js $(& C:\Zanmato\node\node.exe --version)"
