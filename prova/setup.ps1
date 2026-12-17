# Installa, usa e toglie Zanmato come farebbe una persona, su una macchina pulita. Esce con un errore se qualcosa non va.
# -Modello: scarica un modello piccolo e lo usa davvero, sul processore se la macchina non ha una scheda video.
param([Parameter(Mandatory)][string]$Setup, [string]$Foto = 'foto', [string]$Componenti = 'ffmpeg,node', [switch]$Modello, [string]$Lingua = 'en')
$ErrorActionPreference = 'Stop'; $qui = Split-Path -Parent $MyInvocation.MyCommand.Path
$dove = Join-Path $env:LOCALAPPDATA 'Programs\Zanmato'; $dati = Join-Path $env:LOCALAPPDATA 'Zanmato'
[void](New-Item -ItemType Directory -Force $Foto); $Foto = (Resolve-Path $Foto).Path; $log = Join-Path $Foto 'setup.log'
function Assert-Vero($v, $t) { if (-not $v) { throw "Non va: $t" }; Write-Host "  OK  $t" }
function Invoke-Setup([string[]]$altro) { $p = Start-Process $Setup (@('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LANG=$Lingua", "/LOG=`"$log`"") + $altro) -PassThru -Wait; Assert-Vero ($p.ExitCode -eq 0) "setup $altro (uscita $($p.ExitCode))" }

Write-Host "Windows: $((Get-CimInstance Win32_OperatingSystem).Caption) $([Environment]::OSVersion.Version), utente $env:USERNAME"
Invoke-Setup "/COMPONENTS=`"$Componenti`""
Get-Content $log | Select-String 'Scheda:' | ForEach-Object { Write-Host "      $($_.Line)" }
foreach ($f in 'Zanmato.exe', 'lib\WebView2Loader.dll', 'ui\index.html', 'motore\vulkan\llama-server.exe', 'THIRD-PARTY-NOTICES.txt', 'unins000.exe') { Assert-Vero (Test-Path "$dove\$f") "c'è $f" }
Assert-Vero ((Test-Path "$dove\ffmpeg\ffmpeg.exe") -eq ($Componenti -match 'ffmpeg')) 'ffmpeg come scelto'
Assert-Vero ((Test-Path "$dove\node\node.exe") -eq ($Componenti -match 'node')) 'Node.js come scelto'
Assert-Vero ((Test-Path "$dove\motore\cuda\ggml-cuda.dll") -eq ($Componenti -match 'cuda')) 'motore NVIDIA come scelto'

# il motore parte da solo, senza niente di installato oltre al setup
$env:PATH = "$env:windir\System32;$env:windir;$env:windir\System32\WindowsPowerShell\v1.0;" + (($env:PATH -split ';' | Where-Object { $_ -match 'node' -and (Test-Path "$_\node.exe") }) -join ';')
foreach ($m in Get-ChildItem "$dove\motore" -Directory) {
    $esito = & "$($m.FullName)\llama-server.exe" --version 2>&1 | Out-String; Assert-Vero ($LASTEXITCODE -eq 0) "motore $($m.Name): $(($esito -split "`n" | Select-String 'version').Line)"
    & "$($m.FullName)\llama-fit-params.exe" --list-devices 2>&1 | Out-String | Write-Host
}

if ($Modello) {
    '{"Catalogo":"' + ((Resolve-Path "$qui\catalogo-prova.json").Path -replace '\\', '\\') + '"}' | ForEach-Object { [void](New-Item -ItemType Directory -Force $dati); [IO.File]::WriteAllText("$dati\impostazioni.json", $_) }
    $env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = '--remote-debugging-port=9333'; $env:ZANMATO_FFMPEG = if ($Componenti -match 'ffmpeg') { "$dove\ffmpeg\ffmpeg.exe" } else { '' }
    Start-Process "$dove\Zanmato.exe"
    try { & node "$qui\collaudo.mjs" $Foto; if ($LASTEXITCODE) { throw 'Collaudo non riuscito' } }
    finally { foreach ($f in 'errori.txt', 'server.out.log', 'server.err.log', 'models.ini', 'impostazioni.json') { if (Test-Path "$dati\$f") { Copy-Item "$dati\$f" $Foto } } }
    Assert-Vero (-not (Test-Path "$dati\errori.txt")) 'nessun guasto interno'
}

# il setup riaperto toglie quello che non vuoi più, anche con Zanmato aperto
if (-not $Modello) { Start-Process "$dove\Zanmato.exe" '--silenzioso'; Start-Sleep 4; Assert-Vero (Get-Process Zanmato -ErrorAction SilentlyContinue) 'Zanmato si apre' }
Invoke-Setup '/COMPONENTS=""'
Assert-Vero (-not (Test-Path "$dove\ffmpeg") -and -not (Test-Path "$dove\node") -and -not (Test-Path "$dove\motore\cuda")) 'i componenti tolti non ci sono più'

$p = Start-Process "$dove\unins000.exe" '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -PassThru -Wait; Start-Sleep 5
Assert-Vero ($p.ExitCode -eq 0 -and -not (Test-Path "$dove\Zanmato.exe")) 'si disinstalla'
Assert-Vero (-not (Test-Path $dove)) 'la cartella del programma non c''è più'
Assert-Vero (-not (Get-Process Zanmato, llama-server -ErrorAction SilentlyContinue)) 'nessun programma rimasto aperto'
if ($Modello) { Assert-Vero ((Get-ChildItem "$env:USERPROFILE\Zanmato\modelli\*.gguf").Count -ge 1) 'i modelli scaricati restano, se non chiedi di cancellarli' }
Write-Host 'Prova del setup riuscita.'
