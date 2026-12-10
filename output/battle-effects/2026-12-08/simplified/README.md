# 범위 안내와 전장 HP 간소화 — 2026-12-08

실제 Unity BattlePlayback·월드·HUD·기본 자동 카메라로 촬영한 게임 렌더다. 공격 화살표와 캐릭터 위 행동 문구를 제거하고 투사체·전체 범위·피해 숫자를 확인했다. 번호는 체력 바 왼쪽의 팀색 프레임으로 이동하고 머리 위 HP 수치는 제거했다.

![단계별 필드 캡처](effect-sequence.png)

![실제 재생](simulation.gif)

| 파일 | 내용 |
|---|---|
| [attack-flight.png](attack-flight.png) | 별도 화살표 없이 투사체로 발사 방향 표현 |
| [attack-impact.png](attack-impact.png) | 실제 피격 섬광과 음수 피해 숫자 |
| [skill-impact.png](skill-impact.png) | 전체 기하학적 범위·강조된 중심 타일 |
| [persistent-states.png](persistent-states.png) | 화염·고정의 지속 효과와 번호/HP 배치 |
| [simulation.gif](simulation.gif) | 원본 화면의 전장 부분을 자른 재생. 실제 촬영 간격을 프레임 지연에 사용 |
| [frames.json](frames.json) / frames/ | 실제 촬영 시각·공개 HUD 메시지·1600×900 원본 PNG |

재현은 LocalBattle의 유휴 Play mode에서 `Tools/Checks/BattleEffectsPlaybackPreview.cs`를 `script_eval_file`로 실행한다. 경기 상태의 사본으로 일반 공격·고정 스킬·화염 스킬의 임시 타임라인을 만들고, 실제 ActionSpec·EffectArea·ApplyDamage와 재생 이벤트를 사용했다. 적 한 기의 시작 HP를 2로 낮춰 격파를 포함했다. 디버그 전체 시야의 표시 검토이며 실제 경기나 원본 씬에는 저장하지 않는다. 카메라 배율/위치와 기본 예고 0.5초·행동 1.6초·결과 확인 0.9초는 변경하지 않았다.

관측된 공격의 범위 안내는 벽·시야와 관계없이 전장 안의 전체 모양을 표시한다. 실제 피해·임시 시야·입자의 관측 제한은 별개다. 벽/안개를 가로지르는 안내·전장 모서리 자르기·숨은 공격자/피해 비공개는 자동 검사로 확인한다.

`RenderPreview.ps1`은 원본 프레임을 자르고 캡션 시트/GIF로 묶는다. 이펙트 모양·크기·지속시간을 합성으로 바꾸지 않는다. 이전 화살표/문구 버전은 [상위 폴더](../README.md)에 보존했다.

검사 결과는 [Verification.md 40장](../../../../Project/Verification.md#40-2026-12-08-범위-안내와-전장-hp-간소화)에 기록한다. 모바일 실기기와 최대 중첩 부하는 미측정이다.
