# Installa, usa e toglie Zanmato come farebbe una persona, su una macchina pulita. Esce con un errore se qualcosa non va.
# -Modello: scarica un modello piccolo e lo usa davvero, sul processore se la macchina non ha una scheda video.
param([Parameter(Mandatory)][string]$Setup, [string]$Foto = 'foto', [string]$Componenti = 'ffmpeg,node', [switch]$Modello, [string]$Lingua = 'en')
$ErrorActionPreference = 'Stop'; $qui = Split-Path -Parent $MyInvocation.MyCommand.Path
$dove = Join-Path $env:LOCALAPPDATA 'Programs\Zanmato'; $dati = Join-Path $env:LOCALAPPDATA 'Zanmato'
[void](New-Item -ItemType Directory -Force $Foto); $Foto = (Resolve-Path $Foto).Path; $log = Join-Path $Foto 'setup.log'
function Assert-Vero($v, $t) { if (-not $v) { throw "Non va: $t" }; Write-Host "  OK  $t" }
function Invoke-Setup([string[]]$altro) { $p = Start-Process $Setup (@('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LANG=$Lingua", "/LOG=`"$log`"") + $altro) -PassThru -Wait; Assert-Vero ($p.ExitCode -eq 0) "setup $altro (uscita $($p.ExitCode))" }

Write-Host "Windows: $((Get-CimInstance Win32_OperatingSystem).Caption) $([Environment]::OSVersion.Version), utente $env:USERNAME"
$env:XDG_CONFIG_HOME = Join-Path $env:TEMP ('config-test-' + [guid]::NewGuid())
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
# cartelle di qualcun altro, con i nomi dei componenti che non si installano: la prima installazione non le tocca
$altrui = @('ffmpeg', 'node', 'motore\cuda' | Where-Object { $Componenti -notmatch (Split-Path $_ -Leaf) })
foreach ($a in $altrui) { [void](New-Item -ItemType Directory -Force "$dove\$a"); Set-Content "$dove\$a\mio.txt" 'utente' }
Invoke-Setup @('/TASKS="avvio"', "/COMPONENTS=`"$Componenti`"")
foreach ($a in $altrui) { Assert-Vero (Test-Path "$dove\$a\mio.txt") "la cartella $a di qualcun altro resta"; Remove-Item -LiteralPath "$dove\$a" -Recurse }
Assert-Vero ((Get-ItemProperty $run).Zanmato -like '*Zanmato.exe*') 'avvio automatico attivo'
Get-Content $log | Select-String 'Scheda:' | ForEach-Object { Write-Host "      $($_.Line)" }
foreach ($f in 'Zanmato.exe', 'lib\WebView2Loader.dll', 'ui\index.html', 'motore\vulkan\llama-server.exe', 'LICENSE.txt', 'TRADEMARK.txt', 'THIRD-PARTY-NOTICES.txt', 'unins000.exe') { Assert-Vero (Test-Path "$dove\$f") "c'è $f" }
Assert-Vero ((Test-Path "$dove\ffmpeg\ffmpeg.exe") -eq ($Componenti -match 'ffmpeg')) 'ffmpeg come scelto'
Assert-Vero ((Test-Path "$dove\node\node.exe") -eq ($Componenti -match 'node')) 'Node.js come scelto'
Assert-Vero ((Test-Path "$dove\motore\cuda\ggml-cuda.dll") -eq ($Componenti -match 'cuda')) 'motore NVIDIA come scelto'

# il motore parte da solo, senza niente di installato oltre al setup
$env:PATH = "$env:windir\System32;$env:windir;$env:windir\System32\WindowsPowerShell\v1.0;" + (($env:PATH -split ';' | Where-Object { $_ -match 'node' -and (Test-Path "$_\node.exe") }) -join ';')
# Windows PowerShell trasforma stderr in NativeCommandError con 2>&1, anche per --version.
function Invoke-Motore([string]$Exe, [string]$Opzione) {
    $out = Join-Path $Foto 'motore.out'
    $err = Join-Path $Foto 'motore.err'
    $p = Start-Process $Exe $Opzione -NoNewWindow -Wait -PassThru -RedirectStandardOutput $out -RedirectStandardError $err
    Get-Content $out, $err | Write-Host
    Assert-Vero ($p.ExitCode -eq 0) "$Exe $Opzione (uscita $($p.ExitCode))"
}
foreach ($m in Get-ChildItem "$dove\motore" -Directory) {
    Invoke-Motore "$($m.FullName)\llama-server.exe" '--version'
    Invoke-Motore "$($m.FullName)\llama-fit-params.exe" '--list-devices'
}

if ($Componenti -match 'ffmpeg') {
    $png = Join-Path $Foto 'ffmpeg.png'
    & "$dove\ffmpeg\ffmpeg.exe" -v error -y -f lavfi -i color=red:s=64x64 -frames:v 1 $png
    Assert-Vero ($LASTEXITCODE -eq 0 -and (Test-Path $png)) "ffmpeg crea un'immagine (uscita $LASTEXITCODE)"
}

# Se la pagina non risponde: cosa c'è sullo schermo, quali processi, quale WebView2.
function Write-Diagnosi {
    Write-Host '--- diagnosi'
    Get-Process Zanmato, msedgewebview2, llama-server -ErrorAction SilentlyContinue | Format-Table Id, ProcessName, StartTime, Responding -AutoSize | Out-String | Write-Host
    Write-Host ('porta 9333 in ascolto: ' + [bool](Get-NetTCPConnection -LocalPort 9333 -State Listen -ErrorAction SilentlyContinue))
    foreach ($k in 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}', 'HKCU:\Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}') {
        Write-Host "WebView2 $k = $((Get-ItemProperty $k -ErrorAction SilentlyContinue).pv)" }
    Get-ChildItem "${env:ProgramFiles(x86)}\Microsoft\EdgeWebView\Application" -Directory -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "cartella WebView2: $($_.Name)" }
    Get-WinEvent -FilterHashtable @{ LogName = 'Application'; Level = 2; StartTime = (Get-Date).AddMinutes(-15) } -MaxEvents 8 -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "evento: $($_.ProviderName) $($_.Message -replace '\s+', ' ')" }
    try {
        Add-Type -AssemblyName System.Windows.Forms, System.Drawing
        $b = [Windows.Forms.SystemInformation]::VirtualScreen; $img = New-Object Drawing.Bitmap $b.Width, $b.Height
        $g = [Drawing.Graphics]::FromImage($img); $g.CopyFromScreen($b.Location, [Drawing.Point]::Empty, $b.Size); $img.Save((Join-Path $Foto 'schermo.png')); Write-Host 'schermata salvata'
    } catch { Write-Host "schermata non riuscita: $_" }
}

if ($Modello) {
    [void](New-Item -ItemType Directory -Force $dati)
    $config = @{ Catalogo = (Resolve-Path "$qui\catalogo-prova.json").Path; Lingua = $Lingua } | ConvertTo-Json
    [IO.File]::WriteAllText("$dati\impostazioni.json", $config)
    $env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = '--remote-debugging-port=9333'; $env:ZANMATO_FFMPEG = if ($Componenti -match 'ffmpeg') { "$dove\ffmpeg\ffmpeg.exe" } else { '' }
    Start-Process "$dove\Zanmato.exe"
    try { & node "$qui\collaudo.mjs" $Foto $Lingua; if ($LASTEXITCODE) { Write-Diagnosi; throw 'Collaudo non riuscito' } }
    finally { foreach ($f in 'errori.txt', 'server.out.log', 'server.err.log', 'models.ini', 'impostazioni.json') { if (Test-Path "$dati\$f") { Copy-Item "$dati\$f" $Foto } } }
    Assert-Vero (-not (Test-Path "$dati\errori.txt")) 'nessun guasto interno'
    Assert-Vero ((Get-Content "$dati\impostazioni.json" -Raw | ConvertFrom-Json).Giro -eq 'fatto') 'il giro guidato è ricordato e non torna'
}

# il setup riaperto toglie quello che non vuoi più, anche con Zanmato aperto
if (-not $Modello) { Start-Process "$dove\Zanmato.exe" '--silenzioso'; Start-Sleep 4; Assert-Vero (Get-Process Zanmato -ErrorAction SilentlyContinue) 'Zanmato si apre' }
Invoke-Setup @('/TASKS="!avvio,!scrivania"', '/COMPONENTS="!ffmpeg,!node,!cuda"')
Assert-Vero (-not (Get-ItemProperty $run).Zanmato) 'avvio automatico disattivato'

Assert-Vero (-not (Test-Path "$dove\ffmpeg") -and -not (Test-Path "$dove\node") -and -not (Test-Path "$dove\motore\cuda")) 'i componenti tolti non ci sono più'

$plugin = Join-Path $env:XDG_CONFIG_HOME 'opencode\plugins\zanmato'
[void](New-Item -ItemType Directory -Force $plugin)
Copy-Item "$dove\agganci\opencode.js" "$plugin\index.js"
Set-Content "$plugin\funzioni.json" '{}'
Set-Content "$plugin\nota.txt" 'utente'
$p = Start-Process "$dove\unins000.exe" '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -PassThru -Wait; Start-Sleep 5
Assert-Vero ($p.ExitCode -eq 0 -and -not (Test-Path "$dove\Zanmato.exe")) 'si disinstalla'
Assert-Vero ((Test-Path "$plugin\nota.txt") -and -not (Test-Path "$plugin\index.js") -and -not (Test-Path "$plugin\funzioni.json")) 'rimossi solo i file del plugin'
Assert-Vero (-not (Test-Path $dove)) 'la cartella del programma non c''è più'
Assert-Vero (-not (Get-Process Zanmato, llama-server -ErrorAction SilentlyContinue)) 'nessun programma rimasto aperto'
if ($Modello) { Assert-Vero ((Get-ChildItem "$env:USERPROFILE\Zanmato\modelli\*.gguf").Count -ge 1) 'i modelli scaricati restano, se non chiedi di cancellarli' }
Write-Host 'Prova del setup riuscita.'
