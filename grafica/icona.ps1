# Ricrea src\icona.ico da icona.png. Sotto i 100 punti le 60 tacche si impastano: lì lo stesso segno è ridisegnato con meno tacche.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$qui = Split-Path -Parent $MyInvocation.MyCommand.Path
$foto = [Drawing.Image]::FromFile("$qui\icona.png")

function New-Forma([single]$n, [single]$r) {
    $f = New-Object Drawing.Drawing2D.GraphicsPath; $d = 2 * $r
    $f.AddArc(0, 0, $d, $d, 180, 90); $f.AddArc($n - $d, 0, $d, $d, 270, 90); $f.AddArc($n - $d, $n - $d, $d, $d, 0, 90); $f.AddArc(0, $n - $d, $d, $d, 90, 90); $f.CloseFigure(); $f
}
function New-Misura([int]$n) {
    $g = 4 * $n; $b = New-Object Drawing.Bitmap $g, $g; $d = [Drawing.Graphics]::FromImage($b)
    $d.SmoothingMode = 'AntiAlias'; $d.InterpolationMode = 'HighQualityBicubic'; $d.PixelOffsetMode = 'HighQuality'
    $d.SetClip((New-Forma $g ($g * .2)))
    if ($n -ge 100) { $m = 850; $d.DrawImage($foto, (New-Object Drawing.Rectangle 0, 0, $g, $g), (1024 - $m), (1024 - $m), (2 * $m), (2 * $m), 'Pixel') }
    else {
        $d.Clear([Drawing.Color]::FromArgb(18, 20, 22)); $c = $g / 2; $luce = [Drawing.Color]::FromArgb(245, 241, 231); $ambra = [Drawing.Color]::FromArgb(229, 170, 79)
        $quante = if ($n -lt 40) { 12 } else { 24 }; $spessa = $g * $(if ($n -lt 40) { .07 } else { .042 })
        for ($i = 0; $i -lt $quante; $i++) {
            $a = [Math]::PI * 2 * $i / $quante; $lunga = $quante -eq 12 -or $i % 2 -eq 0
            $p = New-Object Drawing.Pen $luce, ([single]($spessa * $(if ($lunga) { 1 } else { .6 }))); $p.StartCap = 'Round'; $p.EndCap = 'Round'
            $da = $g * $(if ($lunga) { .29 } else { .335 }); $fino = $g * .42
            $d.DrawLine($p, [single]($c + [Math]::Cos($a) * $da), [single]($c + [Math]::Sin($a) * $da), [single]($c + [Math]::Cos($a) * $fino), [single]($c + [Math]::Sin($a) * $fino))
        }
        $t = $g * .2; $p = New-Object Drawing.Pen $ambra, ([single]($g * $(if ($n -lt 40) { .085 } else { .06 }))); $p.StartCap = 'Round'; $p.EndCap = 'Round'
        $d.DrawLine($p, [single]($c - $t), [single]($c + $t), [single]($c + $t), [single]($c - $t))
    }
    $d.Dispose()
    $e = New-Object Drawing.Bitmap $n, $n; $d = [Drawing.Graphics]::FromImage($e); $d.InterpolationMode = 'HighQualityBicubic'; $d.PixelOffsetMode = 'HighQuality'
    $d.DrawImage($b, 0, 0, $n, $n); $d.Dispose(); $b.Dispose(); $e
}

$misure = 16, 20, 24, 32, 40, 48, 64, 128, 256
$immagini = foreach ($n in $misure) {
    $m = New-Object IO.MemoryStream; $b = New-Misura $n
    if ($n -eq 256) { $b.Save($m, [Drawing.Imaging.ImageFormat]::Png); , $m.ToArray(); continue }
    # formato classico, letto da tutti: intestazione, punti dal basso verso l'alto, maschera vuota
    $w = New-Object IO.BinaryWriter $m; $riga = [int]([Math]::Ceiling($n / 32) * 4)
    $w.Write([uint32]40); $w.Write([int]$n); $w.Write([int](2 * $n)); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]0); $w.Write([uint32](4 * $n * $n + $riga * $n)); $w.Write([int64]0); $w.Write([int64]0)
    for ($y = $n - 1; $y -ge 0; $y--) { for ($x = 0; $x -lt $n; $x++) { $w.Write([int]$b.GetPixel($x, $y).ToArgb()) } }
    $w.Write((New-Object byte[] ($riga * $n))); , $m.ToArray()
}
$u = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $u
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$misure.Count); $o = 6 + 16 * $misure.Count
for ($i = 0; $i -lt $misure.Count; $i++) {
    $lato = [byte]($misure[$i] % 256)
    $w.Write($lato); $w.Write($lato); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$immagini[$i].Length); $w.Write([uint32]$o); $o += $immagini[$i].Length
}
foreach ($b in $immagini) { $w.Write([byte[]]$b) }
[IO.File]::WriteAllBytes((Join-Path (Split-Path $qui) 'src\icona.ico'), $u.ToArray())
(New-Misura 512).Save("$qui\logo.png", [Drawing.Imaging.ImageFormat]::Png)
