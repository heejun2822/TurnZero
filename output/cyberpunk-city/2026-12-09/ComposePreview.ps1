$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$font = [Drawing.Font]::new('Malgun Gothic', 17, [Drawing.FontStyle]::Bold)
$brush = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(226,239,245))
$names = @('Command core','Wall','Low obstacle','Craft module','Portal entrance','Portal exit','Vision relay')
$labels = @('지휘 기지','벽 / 높은 설비','낮은 장애물','제작 재료 모듈','포털 입구','포털 출구','시야 관측기')
$sheet = [Drawing.Bitmap]::new(1536, 848)
$graphics = [Drawing.Graphics]::FromImage($sheet)
try {
    $graphics.Clear([Drawing.Color]::FromArgb(10,17,23))
    for ($i = 0; $i -lt $names.Count; $i++) {
        $x = ($i % 4) * 384
        $y = [Math]::Floor($i / 4) * 424
        $graphics.DrawString($labels[$i], $font, $brush, [single]($x + 16), [single]($y + 5))
        $source = [Drawing.Image]::FromFile((Join-Path $PSScriptRoot ('models/' + $names[$i] + '.png')))
        try { $graphics.DrawImage($source, [Drawing.Rectangle]::new($x, ($y + 40), 384, 384)) }
        finally { $source.Dispose() }
    }
    $sheet.Save((Join-Path $PSScriptRoot 'models-contact.png'), [Drawing.Imaging.ImageFormat]::Png)
} finally { $graphics.Dispose(); $sheet.Dispose() }

if (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'cyberpunk.png')) {
    $sheet = [Drawing.Bitmap]::new(1500, 590)
    $graphics = [Drawing.Graphics]::FromImage($sheet)
    try {
        $graphics.Clear([Drawing.Color]::FromArgb(10,17,23))
        $names = @('original.png','cyberpunk.png')
        $labels = @('기존 Courtyard','신규 Cyberpunk Depot')
        for ($i = 0; $i -lt 2; $i++) {
            $source = [Drawing.Image]::FromFile((Join-Path $PSScriptRoot $names[$i]))
            try {
                $graphics.DrawString($labels[$i], $font, $brush, [single]($i * 750 + 15), [single]5)
                $graphics.DrawImage($source, [Drawing.Rectangle]::new(($i * 750),40,750,550),
                    [Drawing.Rectangle]::new(400,180,750,550), [Drawing.GraphicsUnit]::Pixel)
            } finally { $source.Dispose() }
        }
        $sheet.Save((Join-Path $PSScriptRoot 'comparison.png'), [Drawing.Imaging.ImageFormat]::Png)
    } finally { $graphics.Dispose(); $sheet.Dispose() }
}
$font.Dispose()
$brush.Dispose()
