# Crea uscita\Zanmato-<versione>.msix per il Microsoft Store. Prima servono compila.ps1 e setup\prepara.ps1 -Cuda: dentro ci sono tutti e due i motori, così chi installa non deve aggiungere niente. Non si firma: lo fa Microsoft.
# -SoloCartella prepara solo uscita\negozio, da provare con: Add-AppxPackage -Register uscita\negozio\AppxManifest.xml
param([string]$Strumenti = '', [switch]$SoloCartella)
$ErrorActionPreference = 'Stop'
$qui = Split-Path -Parent $MyInvocation.MyCommand.Path; $radice = Split-Path -Parent $qui; $pronto = "$radice\setup\pronto"; $dove = "$radice\uscita\negozio"
foreach ($f in "$radice\Zanmato.exe", "$pronto\motore\vulkan\llama-server.exe", "$pronto\motore\cuda\llama-server.exe", "$pronto\motore\cuda\ggml-cuda.dll", "$pronto\ffmpeg\ffmpeg.exe", "$pronto\node\node.exe") { if (-not (Test-Path $f)) { throw "Manca $f" } }
if (-not $Strumenti) { $Strumenti = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\makeappx.exe" -ErrorAction SilentlyContinue | Sort-Object FullName | Select-Object -Last 1 | Split-Path }
if (-not $Strumenti) { throw 'Manca makeappx.exe (Windows SDK)' }

if (Test-Path $dove) { Remove-Item -LiteralPath $dove -Recurse -Force }
foreach ($d in 'lib', 'ui', 'agganci', 'motore\vulkan', 'motore\cuda', 'ffmpeg', 'node', 'Assets') { [void](New-Item -ItemType Directory -Force "$dove\$d") }
Copy-Item "$radice\Zanmato.exe" $dove; Copy-Item "$radice\lib\*.dll" "$dove\lib"
foreach ($d in 'ui', 'agganci') { Copy-Item "$radice\$d\*" "$dove\$d" -Recurse }
foreach ($x in 'vulkan', 'cuda') { Copy-Item "$pronto\motore\$x\*" "$dove\motore\$x" -Recurse }
foreach ($d in 'ffmpeg', 'node') { Copy-Item "$pronto\$d\*" "$dove\$d" -Recurse }
Copy-Item "$radice\LICENSE" "$dove\LICENSE.txt"
foreach ($f in 'TRADEMARK', 'THIRD-PARTY-NOTICES') { Copy-Item "$radice\$f.md" "$dove\$f.txt" }

# icone: con «unplated» la barra di Windows non ci mette sotto un quadrato colorato
Add-Type -AssemblyName System.Drawing
$logo = [Drawing.Image]::FromFile("$radice\grafica\icona.png")
function New-Icona([string]$nome, [int]$w, [int]$h, [double]$parte = 1) {
    $t = New-Object Drawing.Bitmap $w, $h; $g = [Drawing.Graphics]::FromImage($t); $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    $l = [int]([Math]::Min($w, $h) * $parte); $g.DrawImage($logo, [int](($w - $l) / 2), [int](($h - $l) / 2), $l, $l); $g.Dispose(); $t.Save("$dove\Assets\$nome.png"); $t.Dispose()
}
foreach ($s in 100, 200) { $k = $s / 100
    New-Icona "StoreLogo.scale-$s" (50 * $k) (50 * $k); New-Icona "Square44x44Logo.scale-$s" (44 * $k) (44 * $k)
    New-Icona "Square150x150Logo.scale-$s" (150 * $k) (150 * $k) .6; New-Icona "Wide310x150Logo.scale-$s" (310 * $k) (150 * $k) .6 }
foreach ($l in 16, 24, 32, 48, 256) { foreach ($q in '', '_altform-unplated', '_altform-lightunplated') { New-Icona "Square44x44Logo.targetsize-$l$q" $l $l } }
$logo.Dispose()

$v = [version](Get-Item "$radice\Zanmato.exe").VersionInfo.FileVersion; $versione = '{0}.{1}.{2}.0' -f $v.Major, $v.Minor, $v.Build      # lo Store vuole l'ultima cifra a zero
$m = [IO.File]::ReadAllText("$qui\AppxManifest.xml").Replace('{VERSIONE}', $versione); [IO.File]::WriteAllText("$dove\AppxManifest.xml", $m)
$conf = "$radice\uscita\priconfig.xml"
& "$Strumenti\makepri.exe" createconfig /cf $conf /dq en-US /o | Out-Null; if ($LASTEXITCODE) { throw 'makepri createconfig' }
# un file solo: senza questo le lingue e le grandezze finirebbero in pacchetti separati
$c = [xml](Get-Content $conf -Raw); $c.SelectNodes('//packaging') | ForEach-Object { [void]$_.ParentNode.RemoveChild($_) }; $c.Save($conf)
& "$Strumenti\makepri.exe" new /pr $dove /cf $conf /of "$dove\resources.pri" /mn "$dove\AppxManifest.xml" /o | Out-Null; if ($LASTEXITCODE) { throw 'makepri new' }
if ($SoloCartella) { Write-Host "Pronta: $dove"; return }
$f = "$radice\uscita\Zanmato-$versione.msix"
& "$Strumenti\makeappx.exe" pack /d $dove /p $f /o | Select-Object -Last 2; if ($LASTEXITCODE) { throw 'Pacchetto non creato' }
'{0}: {1:N1} MB, sha256 {2}' -f (Split-Path $f -Leaf), ((Get-Item $f).Length / 1MB), (Get-FileHash $f).Hash.ToLower()
