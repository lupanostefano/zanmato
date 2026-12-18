; Setup di Zanmato. Prima: compila.ps1 e setup\prepara.ps1. Poi: ISCC.exe setup\Zanmato.iss
; Installa per l'utente, senza password di amministratore. Tutto quello che mette sta in una cartella sola.
#ifndef Versione
  #define Versione "1.0.0"
#endif
#define Motore "b12977"
#define Pagina "https://github.com/lupanostefano/zanmato"
#define Scarichi "https://github.com/ggml-org/llama.cpp/releases/download/" + Motore + "/"
#define CudaZip "llama-" + Motore + "-bin-win-cuda-13.5-x64.zip"
#define CudaHash "9498ee96fc0f1864422d0d9cc82edb0d5e604e3dc1b4dc80560d356a5d623a6e"
#define CudartZip "cudart-llama-bin-win-cuda-13.5-x64.zip"
#define CudartHash "c2bf4cc202bfbaaa7a0b75f5082457c3811326947bb216059b72839d844e9cba"

[Setup]
AppId={{6B0E5C1E-2F0B-4C37-9B7C-5A4E9D1F7A20}
AppName=Zanmato
AppVersion={#Versione}
AppVerName=Zanmato {#Versione}
AppPublisher=Stefano Lupano
AppCopyright=Copyright (C) 2026 Stefano Lupano. GNU GPL v3
AppPublisherURL={#Pagina}
AppSupportURL={#Pagina}/issues
AppUpdatesURL={#Pagina}/releases
VersionInfoVersion={#Versione}
DefaultDirName={autopf}\Zanmato
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=..\uscita
OutputBaseFilename=Zanmato-Setup-{#Versione}
SetupIconFile=..\src\icona.ico
UninstallDisplayIcon={app}\Zanmato.exe
UninstallDisplayName=Zanmato
Compression=lzma2/ultra64
SolidCompression=yes
LZMAUseSeparateProcess=yes
ArchiveExtraction=full
DisableWelcomePage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
DisableDirPage=auto
WizardStyle=modern dark hidebevels
WizardSizePercent=120,125
WizardBackColor=#0b0d0e
WizardSmallImageFile=..\grafica\logo.png
LanguageDetectionMethod=uilanguage
ShowLanguageDialog=no
CloseApplications=no
RestartApplications=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"

[Types]
Name: "mio"; Description: "Zanmato"; Flags: iscustom

[Components]
; La pagina standard non si vede: la sostituisce quella in fondo, con le spiegazioni. Dalla riga di comando vale /COMPONENTS="cuda,ffmpeg,node"
Name: "cuda"; Description: "NVIDIA engine (CUDA)"
Name: "ffmpeg"; Description: "Videos (ffmpeg)"; Types: mio
Name: "node"; Description: "Web browsing (Node.js)"; Types: mio

[Tasks]
Name: "scrivania"; Description: "{cm:CreateDesktopIcon}"
Name: "avvio"; Description: "{cm:ConWindows}"; Flags: unchecked

[InstallDelete]
; chi toglie la spunta a un componente lo toglie davvero. Alla prima installazione non c'è niente di nostro: quelle cartelle sono di qualcun altro e non si toccano
Type: filesandordirs; Name: "{app}\motore\cuda"; Check: TogliCuda
Type: filesandordirs; Name: "{app}\ffmpeg"; Check: TogliPezzo('ffmpeg', 'ffmpeg\ffmpeg.exe')
Type: filesandordirs; Name: "{app}\node"; Check: TogliPezzo('node', 'node\node.exe')

[Files]
Source: "..\Zanmato.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\lib\*.dll"; DestDir: "{app}\lib"; Flags: ignoreversion
Source: "..\ui\*"; DestDir: "{app}\ui"; Flags: ignoreversion recursesubdirs
Source: "..\agganci\*"; DestDir: "{app}\agganci"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "..\TRADEMARK.md"; DestDir: "{app}"; DestName: "TRADEMARK.txt"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; DestName: "THIRD-PARTY-NOTICES.txt"; Flags: ignoreversion
Source: "pronto\motore\vulkan\*"; DestDir: "{app}\motore\vulkan"; Flags: ignoreversion
Source: "pronto\ffmpeg\*"; DestDir: "{app}\ffmpeg"; Components: ffmpeg; Flags: ignoreversion
Source: "pronto\node\*"; DestDir: "{app}\node"; Components: node; Flags: ignoreversion recursesubdirs
Source: "{tmp}\{#CudaZip}"; DestDir: "{app}\motore\cuda"; Check: PrendiCuda; Flags: external extractarchive ignoreversion recursesubdirs
Source: "{tmp}\{#CudartZip}"; DestDir: "{app}\motore\cuda"; Check: PrendiCuda; Flags: external extractarchive ignoreversion recursesubdirs
Source: "pronto\vcrt\*"; DestDir: "{app}\motore\cuda"; Check: PrendiCuda; Flags: ignoreversion
Source: "pronto\MicrosoftEdgeWebview2Setup.exe"; DestDir: "{tmp}"; Check: SenzaWebView2; Flags: deleteafterinstall
; servono prima di installare, per riconoscere la scheda video
Source: "..\Zanmato.exe"; DestDir: "{tmp}"; DestName: "ZanmatoPC.exe"; Flags: dontcopy

[Icons]
Name: "{autoprograms}\Zanmato"; Filename: "{app}\Zanmato.exe"
Name: "{autodesktop}\Zanmato"; Filename: "{app}\Zanmato.exe"; Tasks: scrivania

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Zanmato"; ValueData: """{app}\Zanmato.exe"" --silenzioso"; Tasks: avvio; Check: Riapri('no')
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Zanmato"; Tasks: not avvio; Flags: deletevalue dontcreatekey; Check: Riapri('no')
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Zanmato"; Flags: uninsdeletevalue dontcreatekey

[Run]
Filename: "{tmp}\MicrosoftEdgeWebview2Setup.exe"; Parameters: "/silent /install"; StatusMsg: "{cm:MettoWebView2}"; Check: SenzaWebView2
; dopo un aggiornamento chiesto da Zanmato: si riapre da solo, in vista oppure solo con l'icona
Filename: "{app}\Zanmato.exe"; Flags: nowait; Check: Riapri('si')
Filename: "{app}\Zanmato.exe"; Parameters: "--silenzioso"; Flags: nowait; Check: Riapri('muto')
Filename: "{app}\Zanmato.exe"; Description: "{cm:LaunchProgram,Zanmato}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{app}\motore\cuda\versione.txt"
Type: dirifempty; Name: "{app}\motore\cuda"
Type: dirifempty; Name: "{app}\motore"
Type: dirifempty; Name: "{app}"

[Messages]
en.WizardSelectTasks=Last choices
it.WizardSelectTasks=Ultime scelte
en.SelectTasksDesc=Then Zanmato is ready.
it.SelectTasksDesc=Poi Zanmato è pronto.
en.SelectTasksLabel2=You can change your mind later.
it.SelectTasksLabel2=Puoi cambiare idea in seguito.

[CustomMessages]
en.ConWindows=Open Zanmato when Windows starts
it.ConWindows=Apri Zanmato all'avvio di Windows
en.MettoWebView2=Installing Microsoft Edge WebView2, needed to draw the window...
it.MettoWebView2=Installo Microsoft Edge WebView2, che serve a disegnare la finestra...
en.Titolo=Choose what to add
it.Titolo=Scegli cosa aggiungere
en.Sotto=Zanmato already works on its own. These parts are optional: open this setup again to add or remove them.
it.Sotto=Zanmato funziona già da solo. Queste parti sono facoltative: riapri questo setup per aggiungerle o toglierle.
en.Cuda=Faster engine for NVIDIA cards (660 MB download)
it.Cuda=Motore più veloce per schede NVIDIA (660 MB da scaricare)
en.CudaSi=The fastest choice for GeForce GTX 16, RTX 20, 30, 40, 50 and later.%nFound on this PC: %1.%nWithout it Zanmato uses the engine already included, which works with NVIDIA, AMD and Intel.
it.CudaSi=La scelta più veloce per GeForce GTX 16, RTX 20, 30, 40, 50 e successive.%nTrovata su questo PC: %1.%nSenza, Zanmato usa il motore già incluso, che va con NVIDIA, AMD e Intel.
en.CudaNo=For GeForce GTX 16, RTX 20 and later, with driver 580 or later.%nFound on this PC: %1.%nZanmato uses the engine already included, which works with NVIDIA, AMD and Intel.
it.CudaNo=Per GeForce GTX 16, RTX 20 e successive, con driver 580 o più recente.%nTrovata su questo PC: %1.%nZanmato usa il motore già incluso, che va con NVIDIA, AMD e Intel.
en.Nessuna=no graphics card, so models run on the processor
it.Nessuna=nessuna scheda video, quindi i modelli girano sul processore
en.Ffmpeg=Videos: ffmpeg (155 MB on disk)
it.Ffmpeg=Video: ffmpeg (155 MB su disco)
en.FfmpegA=Lets your models watch video clips. Without it they can still see photos and screenshots.
it.FfmpegA=Permette ai modelli di guardare i video. Senza, vedono comunque foto e schermate.
en.Node=Web browsing: Node.js (105 MB on disk)
it.Node=Navigazione web: Node.js (105 MB su disco)
en.NodeA=Lets your models open and use web pages from OpenCode, Claude Code and similar programs. You can skip it if you do not use them, or if Node.js is already on this PC.
it.NodeA=Permette ai modelli di aprire e usare pagine web da OpenCode, Claude Code e programmi simili. Non serve se non li usi, o se Node.js è già su questo PC.
en.Scarico=Downloading the NVIDIA engine
it.Scarico=Scarico il motore NVIDIA
en.ScaricoA=About 660 MB from the official llama.cpp page on GitHub. You can stop it: Zanmato works anyway.
it.ScaricoA=Circa 660 MB dalla pagina ufficiale di llama.cpp su GitHub. Puoi fermarlo: Zanmato funziona lo stesso.
en.SenzaCuda=The NVIDIA engine was not downloaded.%n%nZanmato works anyway with the engine for every card. To add the faster one, open this setup again.%n%nTry the download again?
it.SenzaCuda=Il motore NVIDIA non è stato scaricato.%n%nZanmato funziona lo stesso con il motore per tutte le schede. Per aggiungere quello più veloce, riapri questo setup.%n%nRiprovo a scaricarlo?
en.Aperto=Zanmato is still open. Close it from the icon near the clock, then try again.
it.Aperto=Zanmato è ancora aperto. Chiudilo dall'icona vicino all'orologio, poi riprova.
en.ViaDati=Also delete these two folders, with everything inside?%n%nSettings: %1%nModels downloaded by Zanmato: %2%n%nModels kept elsewhere on your PC are not touched.
it.ViaDati=Cancello anche queste due cartelle, con tutto quello che contengono?%n%nImpostazioni: %1%nModelli scaricati da Zanmato: %2%n%nI modelli che stanno altrove nel PC non vengono toccati.

[Code]
var
  Scelte: TWizardPage;
  Scarico: TDownloadWizardPage;
  Spunte: array[0..2] of TNewCheckBox;
  ConCuda, Scaricato, Chiuso, Finito: Boolean;
  Programma: String;
  Scheda: String;

function NomeScelta(I: Integer): String;
begin
  case I of 0: Result := 'cuda'; 1: Result := 'ffmpeg'; else Result := 'node'; end;
end;

{ ---------- che PC è questo ---------- }

procedure GuardaPC;
var F: String; Codice, I, Gb, Meglio: Integer;
begin
  ExtractTemporaryFile('ZanmatoPC.exe'); F := ExpandConstant('{tmp}\pc.ini'); Meglio := -1;
  if Exec(ExpandConstant('{tmp}\ZanmatoPC.exe'), '--schede "' + F + '"', '', SW_HIDE, ewWaitUntilTerminated, Codice) and FileExists(F) then begin
    ConCuda := GetIniInt('pc', 'cuda', 0, 0, 1, F) = 1;
    for I := 0 to GetIniInt('pc', 'quante', 0, 0, 16, F) - 1 do begin
      Gb := GetIniInt('pc', 'gb' + IntToStr(I), 0, 0, 100000, F);
      if Gb > Meglio then begin Meglio := Gb; Scheda := GetIniString('pc', 'scheda' + IntToStr(I), '', F); end;
    end;
  end;
  Log('Scheda: ' + Scheda + ', CUDA: ' + IntToStr(Ord(ConCuda)));
end;

function Riapri(Come: String): Boolean; begin Result := ExpandConstant('{param:RIAPRI|no}') = Come; end;

function SenzaWebView2: Boolean;
var V: String;
begin
  Result := not ((RegQueryStringValue(HKLM32, 'SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}', 'pv', V)
    or RegQueryStringValue(HKCU, 'Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}', 'pv', V)) and (V <> '') and (V <> '0.0.0.0'));
end;

{ ---------- motore NVIDIA ---------- }

function FirmaCuda: String; begin Result := ExpandConstant('{app}\motore\cuda\versione.txt'); end;
function CudaGia: Boolean;
var T: AnsiString;
begin
  Result := LoadStringFromFile(FirmaCuda, T) and (Trim(String(T)) = '{#Motore}') and FileExists(ExpandConstant('{app}\motore\cuda\llama-server.exe'));
end;
{ se il motore nuovo non si è scaricato, quello di prima resta: funziona ancora }
function Nostro(Pezzo: String): Boolean; begin Result := FileExists(ExpandConstant('{app}\unins000.exe')) and FileExists(ExpandConstant('{app}\') + Pezzo); end;
function TogliPezzo(Nome, Pezzo: String): Boolean; begin Result := not WizardIsComponentSelected(Nome) and Nostro(Pezzo); end;
function TogliCuda: Boolean; begin Result := (Scaricato or not WizardIsComponentSelected('cuda')) and Nostro('motore\cuda\llama-server.exe'); end;
function PrendiCuda: Boolean; begin Result := Scaricato; end;

procedure ScaricaCuda;
begin
  if not WizardIsComponentSelected('cuda') or CudaGia then Exit;
  Scarico.Clear;
  Scarico.Add('{#Scarichi}{#CudaZip}', '{#CudaZip}', '{#CudaHash}');
  Scarico.Add('{#Scarichi}{#CudartZip}', '{#CudartZip}', '{#CudartHash}');
  while not Scaricato do begin
    Scarico.Show;
    try
      try
        Scarico.Download; Scaricato := True;
      except
        Log('Motore NVIDIA non scaricato: ' + GetExceptionMessage);
      end;
    finally
      Scarico.Hide;
    end;
    if not Scaricato and (SuppressibleMsgBox(CustomMessage('SenzaCuda'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDNO) then Exit;
  end;
end;

{ ---------- pagina delle scelte ---------- }

procedure InitializeWizard;
var I, Y: Integer; T: TNewStaticText; Nomi, Testi: array[0..2] of String;
begin
  GuardaPC;
  Scelte := CreateCustomPage(wpSelectComponents, CustomMessage('Titolo'), CustomMessage('Sotto'));
  Nomi[0] := CustomMessage('Cuda'); Nomi[1] := CustomMessage('Ffmpeg'); Nomi[2] := CustomMessage('Node');
  if ConCuda then Testi[0] := CustomMessage('CudaSi') else Testi[0] := CustomMessage('CudaNo');
  if Scheda = '' then Scheda := CustomMessage('Nessuna'); Testi[0] := FmtMessage(Testi[0], [Scheda]);
  Testi[1] := CustomMessage('FfmpegA'); Testi[2] := CustomMessage('NodeA'); Y := 0;
  for I := 0 to 2 do begin
    Spunte[I] := TNewCheckBox.Create(Scelte); Spunte[I].Parent := Scelte.Surface;
    Spunte[I].SetBounds(0, Y, Scelte.SurfaceWidth, ScaleY(20)); Spunte[I].Caption := Nomi[I]; Spunte[I].Font.Style := [fsBold];
    Spunte[I].Enabled := (I > 0) or ConCuda; Y := Y + ScaleY(24);
    T := TNewStaticText.Create(Scelte); T.Parent := Scelte.Surface; T.AutoSize := False; T.WordWrap := True;
    T.SetBounds(ScaleX(20), Y, Scelte.SurfaceWidth - ScaleX(20), ScaleY(40)); T.Caption := Testi[I]; T.AdjustHeight; Y := Y + T.Height + ScaleY(16);
  end;
  Scarico := CreateDownloadPage(CustomMessage('Scarico'), CustomMessage('ScaricoA'), nil);
  { la prima volta: il motore NVIDIA è già scelto se la scheda lo regge. Dopo, valgono le scelte di prima }
  if ConCuda and (GetPreviousData('gia', '') = '') and (ExpandConstant('{param:COMPONENTS|-}') = '-') then WizardSelectComponents('cuda');
end;

procedure RegisterPreviousData(Chiave: Integer); begin SetPreviousData(Chiave, 'gia', '1'); end;

function ShouldSkipPage(Quale: Integer): Boolean; begin Result := Quale = wpSelectComponents; end;

procedure CurPageChanged(Quale: Integer);
var I: Integer;
begin
  if Quale = wpSelectTasks then WizardForm.NextButton.Caption := SetupMessage(msgButtonInstall);
  if Quale = Scelte.ID then for I := 0 to 2 do Spunte[I].Checked := WizardIsComponentSelected(NomeScelta(I)) and Spunte[I].Enabled;
end;

function NextButtonClick(Quale: Integer): Boolean;
var I: Integer;
begin
  Result := True;
  if (Quale = Scelte.ID) and not WizardSilent then
    for I := 0 to 2 do if Spunte[I].Checked then WizardSelectComponents(NomeScelta(I)) else WizardSelectComponents('!' + NomeScelta(I));
end;

{ ---------- chiudere, aggiornare, togliere ---------- }

function Chiudi: Boolean;
var Codice, I: Integer; Exe: String;
begin
  Result := True; Exe := ExpandConstant('{app}\Zanmato.exe');
  if not FileExists(Exe) then Exit;
  Exec(Exe, '--esci', '', SW_HIDE, ewWaitUntilTerminated, Codice);
  for I := 1 to 120 do begin if not CheckForMutexes('Local\Zanmato') then Break; Sleep(500); end;
  Result := not CheckForMutexes('Local\Zanmato');
  if Result then begin Exec(Exe, '--esci', '', SW_HIDE, ewWaitUntilTerminated, Codice); Sleep(500); end;   { un llama.cpp rimasto acceso da solo }
end;

function PrepareToInstall(var Riavvia: Boolean): String;
begin
  Result := '';
  ScaricaCuda;
  if Chiudi then begin Chiuso := True; Programma := ExpandConstant('{app}\Zanmato.exe'); end else Result := CustomMessage('Aperto');
end;

procedure CurStepChanged(Passo: TSetupStep);
begin
  if (Passo = ssPostInstall) and Scaricato then SaveStringToFile(FirmaCuda, '{#Motore}', False);
  if Passo = ssDone then Finito := True;
end;

{ aggiornamento interrotto a metà strada: Zanmato si riapre lo stesso }
procedure DeinitializeSetup;
var Codice: Integer;
begin
  if Chiuso and not Finito and not Riapri('no') and FileExists(Programma) then Exec(Programma, '--silenzioso', '', SW_HIDE, ewNoWait, Codice);
end;

function InitializeUninstall: Boolean;
begin
  Result := Chiudi;
  if not Result then SuppressibleMsgBox(CustomMessage('Aperto'), mbError, MB_OK, IDOK);
end;

procedure CurUninstallStepChanged(Passo: TUninstallStep);
var Dati, Gguf, Conf: String; Testo: AnsiString;
begin
  if Passo = usUninstall then begin
    Conf := GetEnv('XDG_CONFIG_HOME'); if Conf = '' then Conf := GetEnv('USERPROFILE') + '\.config';
    Conf := Conf + '\opencode\plugins\zanmato';
    try
      if FileExists(Conf + '\index.js') and FileExists(ExpandConstant('{app}\agganci\opencode.js')) and
         (GetSHA256OfFile(Conf + '\index.js') = GetSHA256OfFile(ExpandConstant('{app}\agganci\opencode.js'))) then begin
        DeleteFile(Conf + '\index.js');
        DeleteFile(Conf + '\funzioni.json');
        RemoveDir(Conf);
      end;
      // il profilo di Codex, solo se l'ha scritto Zanmato
      Conf := GetEnv('CODEX_HOME'); if Conf = '' then Conf := GetEnv('USERPROFILE') + '\.codex';
      Conf := Conf + '\zanmato.config.toml';
      if LoadStringFromFile(Conf, Testo) and (Pos('# Scritto da Zanmato', String(Testo)) = 1) then DeleteFile(Conf);
    except
      Log(GetExceptionMessage);
    end;
  end;
  if Passo <> usPostUninstall then Exit;
  Dati := ExpandConstant('{localappdata}\Zanmato'); Gguf := GetEnv('USERPROFILE') + '\Zanmato\modelli';
  if (DirExists(Dati) or DirExists(Gguf)) and (SuppressibleMsgBox(FmtMessage(CustomMessage('ViaDati'), [Dati, Gguf]), mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES) then begin
    DelTree(Dati, True, True, True); DelTree(Gguf, True, True, True); RemoveDir(GetEnv('USERPROFILE') + '\Zanmato');
  end;
end;
