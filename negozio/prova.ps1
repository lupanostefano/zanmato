# Prova Zanmato dentro il suo pacchetto: registra uscita\negozio (serve la modalità sviluppatore) oppure installa -Msix, che deve essere firmato.
# Usa un profilo e una cartella OpenCode di prova. Alla fine toglie il pacchetto. -Accendi: con -Modelli, prova i due motori. -Altro: un comando in più da eseguire dentro il pacchetto.
param([string]$Msix = '', [string]$Modelli = '', [switch]$Accendi, [string]$Altro = '', [string]$AltroArgomenti = '')
$ErrorActionPreference = 'Stop'
$radice = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path); $nome = 'HikariHasegawa.Zanmato'
if (Get-AppxPackage $nome) { throw 'Zanmato dello Store è già installato: non lo tocco' }
if (Get-NetTCPConnection -LocalPort 9333 -State Listen -ErrorAction SilentlyContinue) { throw 'porta 9333 occupata' }
$d = Join-Path $env:USERPROFILE ('zanmato-prova-store-' + [guid]::NewGuid().ToString('N').Substring(0, 8)); $esito = 1
foreach ($x in 'oc', 'modelli') { [void](New-Item -ItemType Directory "$d\$x") }
[IO.File]::WriteAllText("$d\oc\opencode.json", '{ "providers": {} }')      # forma di OpenCode 2: vale anche dove OpenCode non è installato
if (-not $Modelli) {
    # un modello vuoto: basta per l'elenco e per OpenCode, non si accende
    $Modelli = "$d\modelli"; $m = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $m
    $w.Write([Text.Encoding]::ASCII.GetBytes('GGUF')); $w.Write([uint32]3); $w.Write([uint64]0); $w.Write([uint64]4)
    foreach ($kv in @('general.architecture', 'qwen3'), @('general.name', 'Prova 1B')) { foreach ($i in 0, 1) { $b = [Text.Encoding]::UTF8.GetBytes($kv[$i]); $w.Write([uint64]$b.Length); $w.Write($b); if ($i -eq 0) { $w.Write([uint32]8) } } }
    foreach ($kv in @('qwen3.context_length', 4096), @('qwen3.block_count', 28)) { $b = [Text.Encoding]::UTF8.GetBytes($kv[0]); $w.Write([uint64]$b.Length); $w.Write($b); $w.Write([uint32]4); $w.Write([uint32]$kv[1]) }
    [IO.File]::WriteAllBytes("$Modelli\prova-1b.gguf", $m.ToArray())
}
try {
    if ($Msix) { Add-AppxPackage $Msix } else { Add-AppxPackage -Register "$radice\uscita\negozio\AppxManifest.xml" }
    $k = Get-AppxPackage $nome; Write-Host "$($k.PackageFullName) in $($k.InstallLocation)"
    $dati = "$env:LOCALAPPDATA\Packages\$($k.PackageFamilyName)\LocalState\Store"
    @{ Nome = 'Store'; Porta = 24812; Lingua = 'it'; OpenCode = "$d\oc"; CartellaGguf = "$d\modelli" } | ConvertTo-Json | Set-Content "$d\test.json" -Encoding UTF8
    Set-Content "$d\avvia.cmd" "@set WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=9333`r`n@start `"`" `"$($k.InstallLocation)\Zanmato.exe`" --profilo `"$d\test.json`"" -Encoding ASCII
    Invoke-CommandInDesktopPackage -PackageFamilyName $k.PackageFamilyName -AppId Zanmato -Command cmd.exe -Args "/c `"$d\avvia.cmd`""
    & node "$radice\prova\negozio.mjs" "$d\oc" $dati $Modelli $k.InstallLocation $(if ($Accendi) { 'accendi' }); $esito = $LASTEXITCODE
    if ($Altro) {
        Set-Content "$d\altro.cmd" "@`"$Altro`" $($AltroArgomenti.Replace('{app}', $k.InstallLocation)) > `"$d\altro.txt`" 2>&1`r`n@echo uscita %errorlevel% >> `"$d\altro.txt`"`r`n@echo fine > `"$d\altro.fine`"" -Encoding Default
        Invoke-CommandInDesktopPackage -PackageFamilyName $k.PackageFamilyName -AppId Zanmato -Command cmd.exe -Args "/c `"$d\altro.cmd`""
        for ($i = 0; $i -lt 900 -and -not (Test-Path "$d\altro.fine"); $i++) { Start-Sleep -Milliseconds 200 }
        Get-Content "$d\altro.txt"
    }
} finally {
    $k = Get-AppxPackage $nome
    if ($k) { Get-Process Zanmato, llama-server, node -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$($k.InstallLocation)\*" -or $_.Path -like "$env:LOCALAPPDATA\Packages\$($k.PackageFamilyName)\*" } | Stop-Process -Force; Remove-AppxPackage $k.PackageFullName }
    Remove-Item -LiteralPath $d -Recurse -Force -ErrorAction SilentlyContinue
}
exit $esito
