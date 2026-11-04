$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = $PSScriptRoot
$assetDir = Join-Path $root 'icons-v10'
$pngDir = Join-Path $assetDir '256'
New-Item -ItemType Directory -Path $pngDir -Force | Out-Null
$ink = [System.Drawing.Color]::FromArgb(231, 237, 242)
$cyan = [System.Drawing.Color]::FromArgb(25, 212, 212)
$amber = [System.Drawing.Color]::FromArgb(246, 176, 54)
$muted = [System.Drawing.Color]::FromArgb(148, 166, 180)
$coral = [System.Drawing.Color]::FromArgb(242, 82, 83)
$placements = [System.Collections.Generic.List[object]]::new()
$icons = @{}

function New-Canvas([int]$width, [int]$height)
{
    return [System.Drawing.Bitmap]::new($width, $height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
}

function Get-Graphics([System.Drawing.Bitmap]$bitmap)
{
    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    return $g
}

function Save-Png([System.Drawing.Bitmap]$bitmap, [string]$path)
{
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
}

function New-RoundPath([float]$x, [float]$y, [float]$width, [float]$height, [float]$radius)
{
    $p = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $d = $radius * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $width - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $width - $d, $y + $height - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $height - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function Draw-Round($g, [int[]]$rect, [float]$radius, $fill, $stroke, [float]$lineWidth = 1)
{
    $p = New-RoundPath $rect[0] $rect[1] $rect[2] $rect[3] $radius
    $b = [System.Drawing.SolidBrush]::new($fill)
    $pen = [System.Drawing.Pen]::new($stroke, $lineWidth)
    $g.FillPath($b, $p)
    $g.DrawPath($pen, $p)
    $pen.Dispose()
    $b.Dispose()
    $p.Dispose()
}

function Draw-Text($g, [string]$text, [float]$size, $color, [float[]]$rect, [string]$align = 'Near', [bool]$bold = $false, [string]$family = 'Segoe UI')
{
    $style = [System.Drawing.FontStyle]::Regular
    if ($bold) { $style = [System.Drawing.FontStyle]::Bold }
    $font = [System.Drawing.Font]::new($family, $size, $style, [System.Drawing.GraphicsUnit]::Pixel)
    $brush = [System.Drawing.SolidBrush]::new($color)
    $format = [System.Drawing.StringFormat]::new()
    $format.Alignment = [System.Drawing.StringAlignment]::$align
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center
    $format.FormatFlags = [System.Drawing.StringFormatFlags]::NoWrap
    $g.DrawString($text, $font, $brush, [System.Drawing.RectangleF]::new($rect[0], $rect[1], $rect[2], $rect[3]), $format)
    $format.Dispose()
    $brush.Dispose()
    $font.Dispose()
}

function Copy-Pixels($source, [int[]]$sourceRect, $target, [int]$targetX, [int]$targetY)
{
    $src = $source.LockBits([System.Drawing.Rectangle]::new($sourceRect[0], $sourceRect[1], $sourceRect[2], $sourceRect[3]), [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $dst = $target.LockBits([System.Drawing.Rectangle]::new($targetX, $targetY, $sourceRect[2], $sourceRect[3]), [System.Drawing.Imaging.ImageLockMode]::WriteOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try
    {
        $row = [byte[]]::new($sourceRect[2] * 4)
        for ($y = 0; $y -lt $sourceRect[3]; $y++)
        {
            [System.Runtime.InteropServices.Marshal]::Copy([IntPtr]::Add($src.Scan0, $y * $src.Stride), $row, 0, $row.Length)
            [System.Runtime.InteropServices.Marshal]::Copy($row, 0, [IntPtr]::Add($dst.Scan0, $y * $dst.Stride), $row.Length)
        }
    }
    finally
    {
        $source.UnlockBits($src)
        $target.UnlockBits($dst)
    }
}

function Get-PixelHash($bitmap, [int[]]$rect)
{
    $part = $bitmap.Clone([System.Drawing.Rectangle]::new($rect[0], $rect[1], $rect[2], $rect[3]), [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $data = $part.LockBits([System.Drawing.Rectangle]::new(0, 0, $part.Width, $part.Height), [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $bytes = [byte[]]::new($part.Width * $part.Height * 4)
    for ($y = 0; $y -lt $part.Height; $y++)
    {
        [System.Runtime.InteropServices.Marshal]::Copy([IntPtr]::Add($data.Scan0, $y * $data.Stride), $bytes, $y * $part.Width * 4, $part.Width * 4)
    }
    $part.UnlockBits($data)
    $part.Dispose()
    $sha = [System.Security.Cryptography.SHA256]::Create()
    $hash = [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-', '')
    $sha.Dispose()
    return $hash
}

function Get-MeanLuminance($bitmap, [int[]]$rect)
{
    $sum = 0.0
    for ($y = $rect[1]; $y -lt $rect[1] + $rect[3]; $y++)
    {
        for ($x = $rect[0]; $x -lt $rect[0] + $rect[2]; $x++)
        {
            $pixel = $bitmap.GetPixel($x, $y)
            $sum += 0.2126 * $pixel.R + 0.7152 * $pixel.G + 0.0722 * $pixel.B
        }
    }
    return $sum / ($rect[2] * $rect[3])
}

function Draw-Icon($g, [string]$id, [int[]]$rect, $tint, [string]$state, [string]$role)
{
    $matrix = [System.Drawing.Imaging.ColorMatrix]::new()
    $matrix.Matrix00 = 0
    $matrix.Matrix11 = 0
    $matrix.Matrix22 = 0
    $matrix.Matrix40 = $tint.R / 255.0
    $matrix.Matrix41 = $tint.G / 255.0
    $matrix.Matrix42 = $tint.B / 255.0
    $attributes = [System.Drawing.Imaging.ImageAttributes]::new()
    $attributes.SetColorMatrix($matrix)
    $g.DrawImage($icons[$id], [System.Drawing.Rectangle]::new($rect[0], $rect[1], $rect[2], $rect[3]), 0, 0, 256, 256, [System.Drawing.GraphicsUnit]::Pixel, $attributes)
    $attributes.Dispose()
    $placements.Add([ordered]@{ state = $state; role = $role; asset = $id; rect = $rect; tint = @($tint.R, $tint.G, $tint.B) })
}

function Clear-Box($bitmap, [int[]]$rect, [int]$referenceX)
{
    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    for ($y = $rect[1]; $y -lt $rect[1] + $rect[3]; $y++)
    {
        $pen = [System.Drawing.Pen]::new($bitmap.GetPixel($referenceX, $y))
        $g.DrawLine($pen, $rect[0], $y, $rect[0] + $rect[2] - 1, $y)
        $pen.Dispose()
    }
    $g.Dispose()
}

function New-Icon([string]$id)
{
    if ($id -eq 'attack')
    {
        # Preserve the reference silhouette and its transparent sword separations.
        $reference = [System.Drawing.Bitmap]::new((Join-Path $root 'references/attack-crossed-swords-reference.png'))
        $small = New-Canvas 256 256
        $g = Get-Graphics $small
        $matrix = [System.Drawing.Imaging.ColorMatrix]::new()
        $matrix.Matrix00 = 0
        $matrix.Matrix11 = 0
        $matrix.Matrix22 = 0
        $matrix.Matrix40 = $ink.R / 255.0
        $matrix.Matrix41 = $ink.G / 255.0
        $matrix.Matrix42 = $ink.B / 255.0
        $matrix.Matrix03 = -0.2126
        $matrix.Matrix13 = -0.7152
        $matrix.Matrix23 = -0.0722
        $matrix.Matrix33 = 0
        $matrix.Matrix43 = 1
        $attributes = [System.Drawing.Imaging.ImageAttributes]::new()
        $attributes.SetColorMatrix($matrix)
        $g.DrawImage($reference, [System.Drawing.Rectangle]::new(16, 16, 224, 224), 0, 0, $reference.Width, $reference.Height, [System.Drawing.GraphicsUnit]::Pixel, $attributes)
        $attributes.Dispose()
        $g.Dispose()
        $reference.Dispose()
        Save-Png $small (Join-Path $pngDir 'attack.png')
        $small.Dispose()
        return
    }

    $large = New-Canvas 1024 1024
    $g = Get-Graphics $large
    $g.ScaleTransform(4, 4)
    $brush = [System.Drawing.SolidBrush]::new($ink)
    $pen = [System.Drawing.Pen]::new($ink, 17)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    if ($id -eq 'range')
    {
        # A quarter-circle arc, pierced by an outward arrow; no bowstring.
        # Shrink again, keeping the center at the arrow's lower-left origin (48,208).
        $g.DrawArc($pen, -64, 96, 224, 224, 270, 90)
        $g.DrawLine($pen, 48, 208, 193, 63)
        $g.FillPolygon($brush, [System.Drawing.PointF[]]@([System.Drawing.PointF]::new(218, 38), [System.Drawing.PointF]::new(204, 88), [System.Drawing.PointF]::new(168, 52)))
    }
    elseif ($id -eq 'skill')
    {
        $p = [System.Drawing.Drawing2D.GraphicsPath]::new()
        $p.AddBezier(108, 38, 116, 100, 126, 118, 184, 132)
        $p.AddBezier(184, 132, 126, 143, 116, 159, 108, 222)
        $p.AddBezier(108, 222, 100, 159, 90, 143, 32, 132)
        $p.AddBezier(32, 132, 90, 118, 100, 100, 108, 38)
        $p.CloseFigure()
        $g.FillPath($brush, $p)
        $p.Dispose()
        $p = [System.Drawing.Drawing2D.GraphicsPath]::new()
        $p.AddBezier(202, 28, 205, 53, 209, 60, 232, 67)
        $p.AddBezier(232, 67, 209, 74, 205, 81, 202, 106)
        $p.AddBezier(202, 106, 199, 81, 195, 74, 172, 67)
        $p.AddBezier(172, 67, 195, 60, 199, 53, 202, 28)
        $p.CloseFigure()
        $g.FillPath($brush, $p)
        $p.Dispose()
    }
    elseif ($id -eq 'health')
    {
        $p = [System.Drawing.Drawing2D.GraphicsPath]::new()
        $p.AddBezier(128, 218, 108, 200, 36, 147, 36, 93)
        $p.AddBezier(36, 93, 36, 48, 94, 34, 128, 76)
        $p.AddBezier(128, 76, 162, 34, 220, 48, 220, 93)
        $p.AddBezier(220, 93, 220, 147, 148, 200, 128, 218)
        $p.CloseFigure()
        $g.FillPath($brush, $p)
        $p.Dispose()
    }
    $pen.Dispose()
    $brush.Dispose()
    $g.Dispose()
    $small = New-Canvas 256 256
    $g = Get-Graphics $small
    $g.DrawImage($large, [System.Drawing.Rectangle]::new(0, 0, 256, 256), 0, 0, 1024, 1024, [System.Drawing.GraphicsUnit]::Pixel)
    $g.Dispose()
    $large.Dispose()
    Save-Png $small (Join-Path $pngDir "$id.png")
    $small.Dispose()
}

$ids = @('ap', 'phase', 'cooldown', 'damage', 'range', 'area', 'move', 'attack', 'skill', 'equipment', 'craft', 'wait', 'material', 'base', 'health', 'close')
foreach ($id in $ids)
{
    if ($id -in @('range', 'attack', 'skill', 'health'))
    {
        New-Icon $id
    }
    else
    {
        Copy-Item -LiteralPath (Join-Path $root "icons-v6/256/$id.png") -Destination (Join-Path $pngDir "$id.png") -Force
    }
    # All consumers below use the saved 256px PNG, including all new symbols.
    $icons[$id] = [System.Drawing.Bitmap]::new((Join-Path $pngDir "$id.png"))
    if ($icons[$id].Width -ne 256 -or $icons[$id].Height -ne 256) { throw "Invalid icon size: $id" }
}

$atlas = New-Canvas 1024 1024
$iconMetadata = [System.Collections.Generic.List[object]]::new()
for ($i = 0; $i -lt $ids.Count; $i++)
{
    $id = $ids[$i]
    $x = ($i % 4) * 256
    $y = [int][Math]::Floor($i / 4) * 256
    Copy-Pixels $icons[$id] @(0, 0, 256, 256) $atlas $x $y
    $iconMetadata.Add([ordered]@{ id = $id; file = "256/$id.png"; size = @(256, 256); rectTopLeft = @{ x = $x; y = $y; width = 256; height = 256 }; rectUnity = @{ x = $x; y = 1024 - $y - 256; width = 256; height = 256 }; sha256 = (Get-FileHash -LiteralPath (Join-Path $pngDir "$id.png") -Algorithm SHA256).Hash })
}
Save-Png $atlas (Join-Path $assetDir 'icons-v10-sheet.png')
$preview = New-Canvas 1024 1024
$g = Get-Graphics $preview
$g.Clear([System.Drawing.Color]::FromArgb(12, 23, 32))
$g.DrawImageUnscaled($atlas, 0, 0)
$g.Dispose()
Save-Png $preview (Join-Path $assetDir 'icons-v10-preview.png')
$preview.Dispose()

$sourceSelected = [System.Drawing.Bitmap]::new((Join-Path $root 'turnzero-ui-selected-v6.png'))
$sourceUnselected = [System.Drawing.Bitmap]::new((Join-Path $root 'turnzero-ui-unselected-v6.png'))
$selected = New-Canvas $sourceSelected.Width $sourceSelected.Height
$unselected = New-Canvas $sourceUnselected.Width $sourceUnselected.Height
Copy-Pixels $sourceSelected @(0, 0, $selected.Width, $selected.Height) $selected 0 0
Copy-Pixels $sourceUnselected @(0, 0, $unselected.Width, $unselected.Height) $unselected 0 0

function Draw-Health($g, [string]$value, [int]$centerX, [int]$centerY, $color, [string]$state, [string]$role)
{
    $font = [System.Drawing.Font]::new('Segoe UI', 16, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
    $textWidth = [int][Math]::Ceiling($g.MeasureString($value, $font).Width)
    $font.Dispose()
    $width = 18 + 3 + $textWidth
    $left = [int][Math]::Round($centerX - $width / 2)
    Draw-Icon $g 'health' @($left, ($centerY - 9), 18, 18) $color $state "$role-health"
    Draw-Text $g $value 16 $color @(($left + 21), ($centerY - 12), ($textWidth + 8), 24)
}

function Draw-HealthBar($g, [int]$centerX, [int]$y, [float]$ratio, $color, $backgroundColor = $null)
{
    if ($null -eq $backgroundColor) { $backgroundColor = [System.Drawing.Color]::FromArgb(41, 63, 77) }
    Draw-Round $g @(($centerX - 32), $y, 64, 6) 3 $backgroundColor $backgroundColor 0.5
    if ($ratio -gt 0)
    {
        Draw-Round $g @(($centerX - 32), $y, ([int][Math]::Max(6, 64 * $ratio)), 6) 3 $color $color 0.5
    }
}

function Draw-Roster($bitmap, [string]$state, [bool]$own)
{
    $g = Get-Graphics $bitmap
    $top = 12
    $height = 116
    if ($own) { $top = 771; $height = 152 }
    $panel = [System.Drawing.Rectangle]::new(18, $top, 584, $height)
    $path = New-RoundPath 18 $top 584 $height 10
    $background = [System.Drawing.Drawing2D.LinearGradientBrush]::new($panel, [System.Drawing.Color]::FromArgb(5, 30, 38), [System.Drawing.Color]::FromArgb(13, 27, 37), [System.Drawing.Drawing2D.LinearGradientMode]::Horizontal)
    $g.FillPath($background, $path)
    $pen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(99, 121, 132), 1)
    $g.DrawPath($pen, $path)
    $pen.Dispose()
    $background.Dispose()
    $path.Dispose()
    $separator = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(59, 80, 92), 1)
    $g.DrawLine($separator, 130, $top + 14, 130, $top + $height - 14)
    $separator.Dispose()

    $portraitY = $top + 13
    $hpY = $top + 80
    $barY = $top + 94
    $baseColor = $coral
    $baseHealth = '18/30'
    $baseRatio = 0.6
    $teamRole = 'enemy'
    if ($own) { $baseColor = $cyan; $baseHealth = '30/30'; $baseRatio = 1; $teamRole = 'own' }
    Draw-Icon $g 'base' @(43, ($portraitY - 1), 64, 64) $baseColor $state "$teamRole-base"
    Draw-Health $g $baseHealth 75 $hpY $ink $state "$teamRole-base"
    Draw-HealthBar $g 75 $barY $baseRatio $baseColor
    if (!$own)
    {
        Draw-Round $g @(87, ($top + 9), 36, 18) 4 ([System.Drawing.Color]::FromArgb(19, 34, 44)) ([System.Drawing.Color]::FromArgb(100, 119, 132))
        Draw-Text $g '2T' 12 $ink @(88, ($top + 8), 34, 20) 'Center'
    }

    $centers = @(178, 268, 358, 448, 538)
    $ownSourceX = @(167, 253, 334, 418, 500)
    # Maximum HP is public. Never-observed characters default to their full HP.
    $health = @('10/14', '5/7', '10/10', '9/9', '6/6')
    $ratios = @((10.0 / 14), (5.0 / 7), 1, 1, 1)
    if ($own) { $health = @('14/14', '7/7', '10/10', '9/9', '6/6'); $ratios = @(1, 1, 1, 1, 1) }
    $orderIds = @('skill', 'move', 'attack', 'wait', 'wait')
    for ($i = 0; $i -lt 5; $i++)
    {
        $cx = $centers[$i]
        $portraitRect = [System.Drawing.Rectangle]::new($cx - 33, $portraitY, 66, 56)
        $clip = New-RoundPath ($cx - 33) $portraitY 66 56 6
        $saved = $g.Save()
        $g.SetClip($clip)
        # Reuse the clean numbered portraits for both teams, avoiding baked-in eye symbols.
        $g.DrawImage($sourceSelected, $portraitRect, $ownSourceX[$i], 806, 63, 50, [System.Drawing.GraphicsUnit]::Pixel)
        if (!$own -and $i -gt 0)
        {
            # Keep the source's 1-5 index bright while dimming unseen portrait artwork.
            $dimRegion = [System.Drawing.Region]::new($portraitRect)
            $dimRegion.Exclude([System.Drawing.Rectangle]::new($cx - 31, $portraitY + 1, 18, 19))
            $shade = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(190, 2, 10, 16))
            $g.FillRegion($shade, $dimRegion)
            $shade.Dispose()
            $dimRegion.Dispose()
        }
        $g.Restore($saved)
        $borderColor = [System.Drawing.Color]::FromArgb(132, 148, 159)
        if ($own -and $state -eq 'selected' -and $i -eq 0) { $borderColor = $cyan }
        $borderPen = [System.Drawing.Pen]::new($borderColor, 1.3)
        $g.DrawPath($borderPen, $clip)
        $borderPen.Dispose()
        $clip.Dispose()
        # Visible enemies have no upper-right badge. Unseen enemies show age or '-'.
        if (!$own -and $i -gt 0)
        {
            Draw-Round $g @(($cx - 8), ($portraitY - 2), 41, 18) 4 ([System.Drawing.Color]::FromArgb(19, 34, 44)) ([System.Drawing.Color]::FromArgb(100, 119, 132))
            $lastSeen = '-'
            if ($i -eq 1) { $lastSeen = '2T' }
            Draw-Text $g $lastSeen 12 $ink @(($cx - 8), ($portraitY - 3), 41, 20) 'Center'
        }
        $hpColor = $ink
        $hpBarColor = $baseColor
        $hpBarBackground = $null
        if (!$own -and $i -gt 0)
        {
            $hpColor = [System.Drawing.Color]::FromArgb(111, 123, 132)
            $hpBarColor = [System.Drawing.Color]::FromArgb(125, 43, 46)
            $hpBarBackground = [System.Drawing.Color]::FromArgb(24, 39, 49)
        }
        Draw-Health $g $health[$i] $cx $hpY $hpColor $state "$teamRole-character-$($i + 1)"
        Draw-HealthBar $g $cx $barY $ratios[$i] $hpBarColor $hpBarBackground
        if ($own)
        {
            # The same 76x32 badge is centered under every 66px portrait.
            $badgeX = $cx - 38
            $badgeY = $top + 108
            Draw-Round $g @($badgeX, $badgeY, 76, 32) 7 ([System.Drawing.Color]::FromArgb(15, 29, 38)) ([System.Drawing.Color]::FromArgb(111, 132, 147))
            if ($i -lt 3)
            {
                Draw-Icon $g $orderIds[$i] @(($cx - 30), ($badgeY + 2), 28, 28) $ink $state "own-order-$($i + 1)"
                $cost = '2 AP'
                if ($i -eq 0) { $cost = '4 AP' }
                Draw-Text $g $cost 13 $ink @(($cx - 1), ($badgeY + 1), 34, 30) 'Center'
            }
            else
            {
                Draw-Icon $g 'wait' @(($cx - 14), ($badgeY + 2), 28, 28) $ink $state "own-order-$($i + 1)"
            }
        }
    }
    $g.Dispose()
}

foreach ($pair in @(@($selected, 'selected'), @($unselected, 'unselected')))
{
    $bitmap = $pair[0]
    $state = $pair[1]
    Draw-Roster $bitmap $state $false
    Draw-Roster $bitmap $state $true
    # Replace reserved world symbols with the exact files used by the sheet.
    Clear-Box $bitmap @(584, 485, 25, 23) 610
    Clear-Box $bitmap @(737, 577, 25, 23) 763
    $g = Get-Graphics $bitmap
    Draw-Icon $g 'skill' @(585, 485, 24, 24) $ink $state 'world-order-1'
    Draw-Icon $g 'attack' @(738, 577, 24, 24) $ink $state 'world-order-3'
    $g.Dispose()
    Clear-Box $bitmap @(1255, 36, 400, 20) 1253
    $g = Get-Graphics $bitmap
    $caption = 'UI CONCEPT / 선택 해제 · v10'
    if ($state -eq 'selected') { $caption = 'UI CONCEPT / 선택 상태 · v10' }
    Draw-Text $g $caption 13 $muted @(1255, 36, 397, 20) 'Far' $false 'Malgun Gothic'
    $g.Dispose()
}

# Center the two-row name/HP block beside the portrait, using the former order row.
Clear-Box $selected @(1316, 69, 297, 76) 1610
$g = Get-Graphics $selected
Draw-Round $g @(1321, 80, 38, 22) 5 ([System.Drawing.Color]::FromArgb(37, 54, 65)) ([System.Drawing.Color]::FromArgb(66, 86, 99))
Draw-Text $g '#1' 16 $ink @(1321, 79, 38, 24) 'Center'
Draw-Text $g 'VANGUARD' 20 $ink @(1370, 77, 235, 29)
Draw-Icon $g 'health' @(1325, 112, 24, 24) $ink 'selected' 'selected-character-health'
Draw-Text $g '14/14' 18 $ink @(1355, 111, 78, 27)
Draw-Round $g @(1442, 119, 168, 12) 6 $cyan ([System.Drawing.Color]::FromArgb(18, 247, 244))
$g.Dispose()
# The inventory grid itself communicates its purpose; remove the bag symbol.
Clear-Box $selected @(1237, 683, 33, 35) 1275

# Replace command icons without touching labels, hotkeys, or the reserved border.
foreach ($item in @(@('attack', 1355, 1385), @('skill', 1439, 1469)))
{
    $id = $item[0]
    $cx = [int]$item[1]
    $reference = [int]$item[2]
    Clear-Box $selected @(($cx - 10), 173, 20, 5) $reference
    Clear-Box $selected @(($cx - 20), 178, 40, 31) $reference
    $g = Get-Graphics $selected
    $color = $ink
    if ($id -eq 'skill') { $color = $amber }
    Draw-Icon $g $id @(($cx - 16), 175, 32, 32) $color 'selected' "command-$id"
    $g.Dispose()
}

# Rebuild the description card so replacement symbols leave no old pixels.
Clear-Box $selected @(1231, 260, 415, 207) 1227
$g = Get-Graphics $selected
Draw-Round $g @(1233, 262, 409, 203) 7 ([System.Drawing.Color]::FromArgb(9, 26, 35)) ([System.Drawing.Color]::FromArgb(65, 87, 100))
Draw-Icon $g 'skill' @(1248, 263, 40, 40) $amber 'selected' 'action-title'
Draw-Text $g 'BREACH' 22 $ink @(1303, 266, 280, 33)
$gridPen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(57, 78, 89), 1)
foreach ($y in @(303, 349, 395)) { $g.DrawLine($gridPen, 1246, $y, 1629, $y) }
foreach ($x in @(1373, 1503)) { $g.DrawLine($gridPen, $x, 303, $x, 395) }
$gridPen.Dispose()
$statIds = @('ap', 'phase', 'cooldown', 'damage', 'range', 'area')
$statValues = @('4', '3', '1', '6', '2', '1')
$statCenters = @(1290, 1419, 1555)
$numberCenters = @(1330, 1465, 1594)
for ($i = 0; $i -lt 6; $i++)
{
    $rowY = 326
    if ($i -gt 2) { $rowY = 373 }
    $column = $i % 3
    Draw-Icon $g $statIds[$i] @(($statCenters[$column] - 20), ($rowY - 20), 40, 40) $ink 'selected' "stat-$($statIds[$i])"
    Draw-Text $g $statValues[$i] 20 $ink @(($numberCenters[$column] - 20), ($rowY - 22), 40, 44) 'Center'
}
Draw-Text $g '선택한 타일의 좁은 범위를 강하게 공격합니다.' 17 $ink @(1253, 403, 385, 25) 'Near' $false 'Malgun Gothic'
Draw-Text $g '이동 이후 공격 페이즈에 실행됩니다.' 17 $ink @(1253, 429, 385, 25) 'Near' $false 'Malgun Gothic'
$g.Dispose()

# Both states receive byte-identical pixels for the entire main panel.
$mainRect = @(1219, 490, 435, 396)
Copy-Pixels $selected $mainRect $unselected $mainRect[0] $mainRect[1]
Save-Png $selected (Join-Path $root 'turnzero-ui-selected-v10.png')
Save-Png $unselected (Join-Path $root 'turnzero-ui-unselected-v10.png')

$crops = @(
    @('turnzero-ui-roster-v10.png', @(18, 771, 584, 152)),
    @('turnzero-ui-enemy-roster-v10.png', @(18, 12, 584, 116)),
    @('turnzero-ui-detail-v10.png', @(1219, 61, 435, 416))
)
foreach ($crop in $crops)
{
    $r = $crop[1]
    $part = $selected.Clone([System.Drawing.Rectangle]::new($r[0], $r[1], $r[2], $r[3]), [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    Save-Png $part (Join-Path $root $crop[0])
    $part.Dispose()
}

# Reopen all deliverables for dimension and exact-pixel verification.
$atlasReloaded = [System.Drawing.Bitmap]::new((Join-Path $assetDir 'icons-v10-sheet.png'))
foreach ($meta in $iconMetadata)
{
    $r = $meta.rectTopLeft
    if ((Get-PixelHash $icons[$meta.id] @(0, 0, 256, 256)) -ne (Get-PixelHash $atlasReloaded @($r.x, $r.y, 256, 256))) { throw "Atlas mismatch: $($meta.id)" }
}
$checkSelected = [System.Drawing.Bitmap]::new((Join-Path $root 'turnzero-ui-selected-v10.png'))
$checkUnselected = [System.Drawing.Bitmap]::new((Join-Path $root 'turnzero-ui-unselected-v10.png'))
$mainHash = Get-PixelHash $checkSelected $mainRect
if ($mainHash -ne (Get-PixelHash $checkUnselected $mainRect)) { throw 'Main-panel mismatch' }
$portraitBrightnessRatios = @()
$indexColorDifferences = @()
$hpBrightnessRatios = @()
$previousUi = [System.Drawing.Bitmap]::new((Join-Path $root 'turnzero-ui-selected-v9.png'))
foreach ($cx in @(178, 268, 358, 448, 538))
{
    $enemyLuminance = Get-MeanLuminance $checkSelected @(($cx - 26), 45, 52, 30)
    $ownLuminance = Get-MeanLuminance $checkSelected @(($cx - 26), 804, 52, 30)
    $ratio = $enemyLuminance / $ownLuminance
    $portraitBrightnessRatios += [Math]::Round($ratio, 3)
    if ($cx -eq 178 -and [Math]::Abs($ratio - 1) -gt 0.01) { throw 'Visible enemy portrait was unexpectedly dimmed' }
    if ($cx -ne 178 -and $ratio -gt 0.7) { throw 'Unseen enemy portrait was not dimmed' }
    $currentHpLuminance = Get-MeanLuminance $checkSelected @(($cx - 38), 82, 76, 31)
    $previousHpLuminance = Get-MeanLuminance $previousUi @(($cx - 38), 82, 76, 31)
    $hpRatio = $currentHpLuminance / $previousHpLuminance
    $hpBrightnessRatios += [Math]::Round($hpRatio, 3)
    if ($cx -eq 178 -and [Math]::Abs($hpRatio - 1) -gt 0.01) { throw 'Visible enemy HP was unexpectedly dimmed' }
    if ($cx -ne 178 -and $hpRatio -gt 0.75) { throw 'Unseen enemy HP was not dimmed' }
    # Allow a 2/255 color-rounding difference from GDI's subpixel image sampling.
    $maxIndexDifference = 0
    for ($indexY = 0; $indexY -lt 13; $indexY++)
    {
        for ($indexX = 0; $indexX -lt 11; $indexX++)
        {
            $enemyIndex = $checkSelected.GetPixel($cx - 27 + $indexX, 28 + $indexY)
            $ownIndex = $checkSelected.GetPixel($cx - 27 + $indexX, 787 + $indexY)
            foreach ($channel in @('R', 'G', 'B'))
            {
                $maxIndexDifference = [Math]::Max($maxIndexDifference, [Math]::Abs([int]$enemyIndex.$channel - [int]$ownIndex.$channel))
            }
        }
    }
    $indexColorDifferences += $maxIndexDifference
    if ($maxIndexDifference -gt 2) { throw 'Enemy index number differs from friendly index' }
}
$previousUi.Dispose()
$verification = [ordered]@{ individualCount = $ids.Count; individualSize = @(256, 256); atlasSize = @(1024, 1024); atlasCellsEqualIndividualPngs = $true; mainRect = $mainRect; bothStateMainPixelIdentical = $true; bothStateMainSha256 = $mainHash; rosterColumnCenters = @(178, 268, 358, 448, 538); ownOrderBadgeSize = @(76, 32); ownOrderBadgeBottomMargin = 12; unobservedEnemyHealth = @('10/10', '9/9', '6/6'); rangeArcRadius = 112; previousRangeArcRadius = 136; rangeArcCenter = @(48, 208); enemyLastSeen = @('visible', '2T', '-', '-', '-'); enemyIndicesMatchFriendly = $true; enemyIndexMaxChannelDifference = $indexColorDifferences; enemyPortraitBrightnessRatio = $portraitBrightnessRatios; enemyHpBrightnessRatioToV9 = $hpBrightnessRatios }
$inherited = Get-Content -LiteralPath (Join-Path $root 'icons-v6/manifest.json') -Raw | ConvertFrom-Json
$unchangedPlacements = @($inherited.uiPlacements | Where-Object { $_.role -in @('craft-material-cost', 'selection-close', 'world-order-2', 'world-order-4', 'world-order-5', 'inventory-material', 'reserved-ap', 'settings') -or $_.role -like 'ap-pip-*' })
$uiFiles = @('turnzero-ui-selected-v10.png', 'turnzero-ui-unselected-v10.png', 'turnzero-ui-roster-v10.png', 'turnzero-ui-enemy-roster-v10.png', 'turnzero-ui-detail-v10.png')
$uiMetadata = @($uiFiles | ForEach-Object { [ordered]@{ file = "../$_"; sha256 = (Get-FileHash -LiteralPath (Join-Path $root $_) -Algorithm SHA256).Hash } })
$manifest = [ordered]@{ version = 10; method = 'User-authorized local alpha extraction, vector-style drawing, PNG rasterization, and deterministic PNG compositing'; atlas = 'icons-v10-sheet.png'; preview = 'icons-v10-preview.png'; atlasSize = @(1024, 1024); grid = @{ columns = 4; rows = 4; cellWidth = 256; cellHeight = 256; originX = 0; originY = 0; gutter = 0 }; icons = @($iconMetadata.ToArray()); uiPlacements = @($placements.ToArray()) + $unchangedPlacements; verification = $verification; uiImages = $uiMetadata; changes = @('range: arc radius reduced from 136 to 112 with lower-left center anchored at arrow origin', 'unseen enemy HP: dim heart, value, bar fill, and bar track') }
$manifest | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $assetDir 'manifest.json') -Encoding UTF8
@'
# TurnZero UI 아이콘 v10

- 개별 아이콘 16개: 256×256 RGBA PNG. 시트: 1024×1024 RGBA PNG.
- 4열×4행, 셀 256×256, 간격·외곽 여백 0. 좌표와 해시는 manifest.json 참조.
- 1행: ap / phase / cooldown / damage
- 2행: range / area / move / attack
- 3행: skill / equipment / craft / wait
- 4행: material / base / health / close

공격은 사용자가 제공한 쌍검 이미지의 실루엣을 단색·투명 PNG로 정리했다.
두 검이 겹치는 곳, 손잡이와 가드 사이의 투명 간격을 유지했다.
사거리의 사분호 반지름을 136에서 112로 약 18% 더 줄였다.
호의 중심 (48,208)을 화살표의 왼쪽 아래 시작점과 일치시켰다. 256px 캔버스는 유지한다.
스킬(큰 사각별과 작은 별)과 그 외 아이콘은 이전 형태를 유지했다.
HP용 하트는 별도 health.png이며, 피해는 기존의 금이 간 하트 damage.png를 유지한다.
시트의 기존 inventory 칸은 더 이상 쓰지 않는 가방 대신 health로 교체했다.

사용자가 승인한 로컬 합성 방식으로 제작했다. 개별 PNG를 먼저 저장하고 다시 읽어,
시트와 UI의 모든 해당 위치에 같은 파일을 사용했다. UI에는 표시 크기와 색상만 적용했다.
build-v10.ps1로 v6 원본에서 재현할 수 있다. 이미지 생성 모델은 사용하지 않았다.

미관측 상대 캐릭터의 공개 최대 HP는 각각 10/10, 9/9, 6/6으로 표시한다.
상대 초상화도 내 로스터와 같은 1~5 번호를 사용한다. 현재 관측 중인 적은 정상 밝기로,
우상단에 별도 표시 없이 보여준다. 시야 밖의 초상화는 어둡게 처리하며 우상단에 경과 턴을
표시한다. 한 번도 관측하지 않은 적은 '-'로 표시한다. 번호·배지·테두리는 어둡게 하지 않는다.
시야 밖 상대 캐릭터의 HP 하트·수치·체력 바와 빈 트랙도 함께 어둡게 표시한다.
기존 눈·눈 가림 아이콘은 제거했다. 관측한 캐릭터는 현재/마지막으로 관측한 HP를 유지한다.
상세 창은 초상화 옆의 이름과 하트·HP 수치를 세로 중앙에 맞추고 HP 바를 늘렸다.
중복 예약 표시를 제거한 자리에 별도의 정보를 추가하지 않았다.

검증: 개별 PNG의 실제 256×256 크기, 시트의 1024×1024 크기와 모든 셀의 RGBA 픽셀 일치,
두 상태 메인 패널 전체의 픽셀 일치를 확인했다. 로스터 명령 박스는 76×32이며 초상화와
같은 열 중심을 사용한다. 아래쪽 여백은 12px이다.
상대 번호의 형태·밝기가 아군과 같은지(샘플링 색상 오차 최대 2/255), 관측 중인 초상화가 원래 밝기인지,
시야 밖의 초상화가 실제로 어두워졌는지를 결과 PNG에서 확인했다.
이전 시안과 비교해 시야 밖 HP 영역이 어두워졌고 관측 중인 HP 영역의 밝기는 같은지 확인했다.

산출물은 PNG 에셋과 UI 시안이며, Unity 런타임 UI 구현은 이번 작업에 포함하지 않는다.
'@ | Set-Content -LiteralPath (Join-Path $assetDir 'README.md') -Encoding UTF8

Compress-Archive -Path (Join-Path $assetDir '*') -DestinationPath (Join-Path $root 'turnzero-ui-icons-v10.zip') -Force
foreach ($item in @($checkSelected, $checkUnselected, $atlasReloaded, $atlas, $sourceSelected, $sourceUnselected, $selected, $unselected)) { $item.Dispose() }
foreach ($item in $icons.Values) { $item.Dispose() }
$verification | ConvertTo-Json -Compress



