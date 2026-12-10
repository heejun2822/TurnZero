$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$sheet = [Drawing.Bitmap]::new(1620, 1120)
$g = [Drawing.Graphics]::FromImage($sheet)
$title = [Drawing.Font]::new('Malgun Gothic', 18, [Drawing.FontStyle]::Bold)
$note = [Drawing.Font]::new('Malgun Gothic', 12)
$text = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(225,239,245))
$muted = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(132,165,179))
$titles = @('지휘 코어 · 아군','지휘 코어 · 상대','포탈 · 입구','포탈 · 출구','제작 재료 셀','램프형 관측기')
$notes = @('원형 기반 · 중앙 코어 · 보호 프레임','동일한 모델에 팀색 적용','중앙으로 모이는 방향 표시','바깥으로 퍼지는 방향 표시','금색 셀 3개와 회수용 받침','앞선 도시 장애물 디자인과 함께 사용')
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
    $sheet.Save((Join-Path $PSScriptRoot 'device-design.png'))
} finally {
    $g.Dispose()
    $sheet.Dispose()
    $title.Dispose()
    $note.Dispose()
    $text.Dispose()
    $muted.Dispose()
}
