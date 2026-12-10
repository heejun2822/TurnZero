# 시뮬레이션 이펙트 가독성 검토 — 2026-12-08

최종 게임 프리셋을 실제 Unity 씬의 BattlePlayback·월드·HUD·기본 자동 카메라로 재생했다. AI 생성 시안이 아닌 실제 게임 렌더다. 카메라의 위치/배율과 기본 행동 시간은 검토를 위해 변경하지 않았다.

![단계별 필드 캡처](effect-sequence.png)

![실제 재생의 필드 부분](simulation.gif)

| 파일 | 내용 |
|---|---|
| [attack-flight.png](attack-flight.png) | 공격자 번호/행동, 방향과 비행, 금색 실제 영향 타일 |
| [attack-impact.png](attack-impact.png) | 실제 판정 뒤 주황색 범위, 대상별 피해/HP와 격파 |
| [skill-impact.png](skill-impact.png) | 고정 스킬의 광역 범위와 여러 대상 결과 |
| [persistent-states.png](persistent-states.png) | 낮은 불꽃과 지속 테두리, 고정 대기 표식 |
| [simulation.gif](simulation.gif) | 기본 게임 카메라의 필드 영역을 자른 실제 시퀀스. 각 프레임의 촬영 간격을 GIF 지연 시간으로 사용 |
| [frames.json](frames.json) / frames/ | 프레임별 실제 시각·공개 메시지·원본 1600×900 PNG |
| [씬 백업](scene-backups/EffectReviewBackup-20261208.unity) | 씬 전환 전 보존한 미저장 검토 상태. 원본 씬 파일은 덮어쓰지 않음 |

검토용 타임라인은 DebugSnapshot 사본에 Vanguard 일반 공격 → Binder 고정 스킬 → Pyre 화염 스킬을 구성했다. 실제 ActionSpec·EffectArea·ApplyDamage와 재생 이벤트를 사용하고, 적 한 기의 시작 HP를 2로 낮춰 격파 사례를 포함했다. 디버그 전체 시야에서 다중 대상/중첩과 피아 피해 구분을 검토한 표시용 시퀀스이며 실제 경기 상태나 테스트 픽스처를 원본 씬에 저장하지 않았다. 제한 시야·숨은 발사점/대상의 정보 공개는 별도의 PlayMode 검사로 확인했다.

재현은 LocalBattle을 Play mode로 열고 `Tools/Checks/BattleEffectsPlaybackPreview.cs`를 Unity `script_eval_file`로 실행한다. 캡처 동안만 백그라운드 실행을 켜고 종료 시 복원한다. 프레임 종료 시 CaptureScreenshotAsTexture로 PNG를 기록해 촬영 메시지와 화면을 맞춘다. `RenderPreview.ps1`은 원본 프레임을 잘라 단계별 PNG와 GIF를 만든다. 합성/자르기로 이펙트의 모양·크기·지속시간을 바꾸지 않는다.

기본 예고 0.5초·행동 1.6초·결과 확인 0.9초. 범위는 실행 시작부터 실제 ImpactRequested까지 기다리고, 판정 후 1.7초 유지한 뒤 마지막 0.35초에 사라진다. 입자 복제는 중앙 착탄과 실제 맞은 대상에 집중한다.

검증 기준은 [전체 PlayMode 84/84 XML](../../../Tools/Checks/Results/20261208-effects-readable-all-playmode-final.xml)과 [검증 기록 39장](../../../Project/Verification.md#39-2026-12-08-시뮬레이션-이펙트-가독성)이다. CLI의 상태 캐시/중복 실행과 별개로 최종 통과 XML을 보존했다. 모바일 실기기와 최대 중첩 부하는 미측정이다.
