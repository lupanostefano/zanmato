# Scarica due modelli piccoli con Ollama vero, poi li usa da Zanmato senza copiarli. Solo per macchine di prova.
param([Parameter(Mandatory)][string]$Setup)
$ErrorActionPreference = 'Stop'; $qui = Split-Path -Parent $MyInvocation.MyCommand.Path; $t = $env:RUNNER_TEMP
& curl.exe -fsSL --retry 5 -o "$t\ollama.zip" 'https://github.com/ollama/ollama/releases/download/v0.40.23/ollama-windows-amd64.zip'
if ((Get-FileHash "$t\ollama.zip").Hash -ne 'C43626A8CE01EB4C7B87CC2FECA472871CE4ACF040C8A3DDCCDE176E02AF8358') { throw 'Ollama: impronta diversa' }
[void](New-Item -ItemType Directory "$t\ollama"); & "$env:windir\System32\tar.exe" -xf "$t\ollama.zip" -C "$t\ollama"
$o = Start-Process "$t\ollama\ollama.exe" serve -PassThru -WindowStyle Hidden; Start-Sleep 8
foreach ($m in 'smollm2:135m', 'qwen3:0.6b') {
    $p = Start-Process "$t\ollama\ollama.exe" "pull $m" -PassThru -Wait -NoNewWindow -RedirectStandardError "$t\pull.log" -RedirectStandardOutput "$t\pull.out"
    if ($p.ExitCode) { Get-Content "$t\pull.log" -Tail 5; throw "ollama pull $m" }
}
Stop-Process $o
$p = Start-Process $Setup '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /COMPONENTS=""' -Wait -PassThru; if ($p.ExitCode) { throw "setup: $($p.ExitCode)" }
$env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = '--remote-debugging-port=9333'; Start-Process "$env:LOCALAPPDATA\Programs\Zanmato\Zanmato.exe"
[void](New-Item -ItemType Directory -Force foto); & node "$qui\ollama.mjs" foto; if ($LASTEXITCODE) { throw 'Prova di Ollama non riuscita' }
