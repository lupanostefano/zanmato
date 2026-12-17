# Prove della voce. Senza parametri: solo le frasi scritte (niente rete, niente microfono).
# Con -Modelli: avvia il motore della voce con il modello in quella cartella e gli fa ascoltare 12 frasi dette dalla voce italiana di Windows.
param([string]$Modelli = '', [string]$Motore = '', [string]$Scheda = '', [string]$Wav = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path ([IO.Path]::GetTempPath()) ("zanmato-voce-" + [guid]::NewGuid().ToString('N') + ".exe")
$fatti = $false
try {
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /r:System.Web.Extensions.dll /platform:x64 /nowarn:1701,1702 /main:ProvaVoce "/lib:$root\lib" /r:Microsoft.Web.WebView2.Core.dll /r:Microsoft.Web.WebView2.WinForms.dll /r:Microsoft.CSharp.dll "/out:$exe" "$root\src\*.cs" "$PSScriptRoot\voce.cs"
    if ($LASTEXITCODE) { throw 'Compilazione non riuscita' }
    if (-not $Modelli) { & $exe } else {
        if (-not $Wav) {
            Add-Type -AssemblyName System.Speech
            $s = New-Object System.Speech.Synthesis.SpeechSynthesizer
            $it = $s.GetInstalledVoices() | Where-Object { $_.VoiceInfo.Culture.Name -eq 'it-IT' } | Select-Object -First 1
            if (-not $it) { throw 'Manca una voce italiana di Windows per creare le frasi: passa -Wav con i tuoi file.' }
            $Wav = Join-Path ([IO.Path]::GetTempPath()) ("zanmato-voce-wav-" + [guid]::NewGuid().ToString('N')); New-Item -ItemType Directory $Wav | Out-Null; $fatti = $true
            $s.SelectVoice($it.VoiceInfo.Name)
            $fmt = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(16000, [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen, [System.Speech.AudioFormat.AudioChannel]::Mono)
            $frasi = [ordered]@{
                '01-blocco' = 'Apri il blocco note'; '02-scorri' = 'Scorri giù'; '03-scheda' = 'Nuova scheda'; '04-youtube' = 'Apri YouTube'
                '05-invio' = 'Premi invio'; '06-copia' = 'Copia'; '07-calc' = 'Apri la calcolatrice'; '08-volume' = 'Abbassa il volume'
                '09-detta' = 'Aggiungi un test per la funzione di login e controlla gli errori'
                '10-scrivi' = 'Scrivi ciao Stefano'; '11-cortesia' = 'Per favore apri le impostazioni'; '12-niente' = 'Che bella giornata oggi'
            }
            foreach ($k in $frasi.Keys) { $s.SetOutputToWaveFile((Join-Path $Wav "$k.wav"), $fmt); $s.Speak($frasi[$k]) }
            $s.SetOutputToNull(); $s.Dispose()
            Write-Host "Frasi dette da $($it.VoiceInfo.Name)."
        }
        & $exe $Modelli $Wav $Motore $Scheda
    }
    if ($LASTEXITCODE) { throw 'Prova non riuscita' }
} finally {
    if (Test-Path -LiteralPath $exe) { Remove-Item -LiteralPath $exe }
    if ($fatti) { Get-ChildItem -LiteralPath $Wav -Filter *.wav | Remove-Item; Remove-Item -LiteralPath $Wav }
}
