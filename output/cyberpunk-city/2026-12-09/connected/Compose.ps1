$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$sheet = [Drawing.Bitmap]::new(1620, 1120)
$g = [Drawing.Graphics]::FromImage($sheet)
$title = [Drawing.Font]::new('Malgun Gothic', 18, [Drawing.FontStyle]::Bold)
$note = [Drawing.Font]::new('Malgun Gothic', 12)
$text = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(225,239,245))
$muted = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(132,165,179))
$titles = @('연결형 건물','모서리 건물','낮은 차단벽','관측기 · 아군','관측기 · 상대','관측기 · 설치 중')
$notes = @('외벽과 지붕이 이어지는 구성','연결되는 내부 면의 외벽 생략','시야 통과 · 이동 차단','청록색 센서 렌즈','붉은색 센서 렌즈','팀색 렌즈 숨김')
try {
    $g.Clear([Drawing.Color]::FromArgb(9,14,19))
    for ($i=0; $i -lt 6; $i++) {
        $x=($i%3)*540
        $y=[Math]::Floor($i/3)*560
        $g.DrawString($titles[$i],$title,$text,[single]($x+20),[single]($y+8))
        $g.DrawString($notes[$i],$note,$muted,[single]($x+20),[single]($y+45))
        $img=[Drawing.Image]::FromFile((Join-Path $PSScriptRoot ('details/'+$i+'.png')))
        try { $g.DrawImage($img,[Drawing.Rectangle]::new($x,($y+80),540,480)) }
        finally { $img.Dispose() }
    }
    $sheet.Save((Join-Path $PSScriptRoot 'design-details.png'))
} finally {
    $g.Dispose()
    $sheet.Dispose()
    $title.Dispose()
    $note.Dispose()
    $text.Dispose()
    $muted.Dispose()
}
