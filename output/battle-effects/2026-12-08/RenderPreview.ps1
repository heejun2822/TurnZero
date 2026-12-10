$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$frames = @(Get-Content (Join-Path $root 'frames.json') -Raw | ConvertFrom-Json | Where-Object { $_.width -eq 1600 -and $_.height -eq 900 })
function Shot([string]$message, [string]$name, [double]$fraction) {
    $candidates = @($frames | Where-Object message -eq $message)
    if ($candidates.Count -eq 0) { throw "Missing shot: $message" }
    $chosen = $candidates[[Math]::Min($candidates.Count - 1, [Math]::Floor($candidates.Count * $fraction))]
    Copy-Item -LiteralPath (Join-Path $root ('frames/{0:D4}.png' -f [int]$chosen.frame)) -Destination (Join-Path $root $name)
}
Shot 'P1 #1 / BASIC ATTACK' 'attack-flight.png' 0.6
Shot 'P1 #1 / BASIC ATTACK / HIT / 8 DAMAGE' 'attack-impact.png' 0.2
Shot 'P1 #4 / BINDING SHOT / HIT / 16 DAMAGE' 'skill-impact.png' 0.2
Shot 'PHASE 3 / COMPLETE' 'persistent-states.png' 0.8

Add-Type -AssemblyName System.Drawing
$canvas = [Drawing.Bitmap]::new(1220, 1240)
$graphics = [Drawing.Graphics]::FromImage($canvas)
$font = [Drawing.Font]::new('Segoe UI', 16, [Drawing.FontStyle]::Bold)
$brush = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(225,240,247))
try {
    $graphics.Clear([Drawing.Color]::FromArgb(14,20,29))
    $names = @('attack-flight.png','attack-impact.png','skill-impact.png','persistent-states.png')
    $captions = @('1. ATTACK / DIRECTION','2. HIT / DAMAGE / DEFEAT','3. SKILL / AFFECTED TILES','4. FIRE / ROOT STATUS')
    for ($i = 0; $i -lt 4; $i++) {
        $x = ($i % 2) * 610
        $y = [Math]::Floor($i / 2) * 620
        $graphics.DrawString($captions[$i], $font, $brush, [single]($x+15), [single]($y+5))
        $source = [Drawing.Image]::FromFile((Join-Path $root $names[$i]))
        try { $graphics.DrawImage($source, [Drawing.Rectangle]::new($x,($y+30),610,590), [Drawing.Rectangle]::new(520,130,610,590), [Drawing.GraphicsUnit]::Pixel) }
        finally { $source.Dispose() }
    }
    $canvas.Save((Join-Path $root 'effect-sequence.png'), [Drawing.Imaging.ImageFormat]::Png)
} finally {
    $graphics.Dispose()
    $canvas.Dispose()
    $font.Dispose()
    $brush.Dispose()
}

Add-Type -AssemblyName PresentationCore
$encoder = [Windows.Media.Imaging.GifBitmapEncoder]::new()
for ($i = 0; $i -lt $frames.Count; $i++) {
    $path = Join-Path $root ('frames/{0:D4}.png' -f [int]$frames[$i].frame)
    $bitmap = [Windows.Media.Imaging.BitmapImage]::new()
    $bitmap.BeginInit()
    $bitmap.CacheOption = [Windows.Media.Imaging.BitmapCacheOption]::OnLoad
    $bitmap.UriSource = [Uri]::new($path)
    $bitmap.EndInit()
    $crop = [Windows.Media.Imaging.CroppedBitmap]::new($bitmap, [Windows.Int32Rect]::new(520,130,610,590))
    $metadata = [Windows.Media.Imaging.BitmapMetadata]::new('gif')
    $delay = if ($i + 1 -lt $frames.Count) { $frames[$i+1].seconds - $frames[$i].seconds } else { 0.4 }
    $metadata.SetQuery('/grctlext/Delay', [ushort][Math]::Clamp([Math]::Round($delay * 100), 1, 100))
    if ($i -eq 0) {
        $metadata.SetQuery('/appext/Application', [Text.Encoding]::ASCII.GetBytes('NETSCAPE2.0'))
        $metadata.SetQuery('/appext/Data', [byte[]]@(3,1,0,0,0))
    }
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($crop, $null, $metadata, $null))
}
$stream = [IO.File]::Create((Join-Path $root 'simulation.gif'))
try { $encoder.Save($stream) } finally { $stream.Dispose() }
Get-Item (Join-Path $root 'simulation.gif'), (Join-Path $root 'effect-sequence.png') | Select-Object Name,Length
