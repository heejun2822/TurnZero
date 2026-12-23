# 드래그 경로의 십자 끝점 고정 — 2026-12-23

십자 지점은 드래그 경로의 마지막 타일에 표시한다. 최대 이동 거리 이후 커서를 더 움직여도 그 타일에 남고, 지나온 경로를 되짚으면 줄어든 끝점을 따른다. 일반 이동·은신 이동과 행동 버튼 없는 직접 드래그에 적용한다. 경로 한도를 다 쓴 상태에서는 커서가 맨해튼 사거리 안의 다른 칸을 가리켜도 그 칸으로 옮기지 않는다.

입력 HoverCell은 실제 커서 위치를 유지하고 LocalTileHighlightsView의 표시용 targetCell만 PathPreview 끝점을 사용한다. 명령 경로·거리·AP 규칙과 사거리 바깥에서 버튼을 놓았을 때 경로 끝점으로 예약하는 동작은 유지한다.

| 검사 | 결과 |
|---|---|
| [실제 마우스·터치 경로](drag.json) | **1/1** 통과. 기존 공격 예약을 드래그 이동으로 교체하며 매 스텝 끝점, 최대+1칸·되돌리기·한도를 다 쓴 L자 경로와 사거리 안의 다른 커서 위치, 그 위치에서 버튼 해제. 표시된 십자는 끝점에 하나만 존재 |
| [표현 회귀](presentation.json) | **19/19** 통과. 기존 선택·사거리/범위·예약·이전 경로·공격·시야·부활·AP 부족 표시 |
| [컴파일](compile.json) | 오류/경고 0 |

현재 규칙은 [DevelopmentPlan.md](../../../Project/DevelopmentPlan.md), 디자인 기준은 [FieldIndicators.md](../../../Project/FieldIndicators.md), 실행 기록은 [Verification.md 65장](../../../Project/Verification.md)에서 관리한다.

[최종 편집기](final-editor.json)·[씬](final-scenes.json)은 LocalLobby 비변경·Play 정지·RunInBackground false다. [콘솔](final-console-details.json)의 현재 오류는 0이다. 표현 회귀검사의 기존 AnimatorController 경고 2건은 로그에 구분해 남겼다. [테스트 폰트 캐시](font-cache-preservation.json)는 시작 시점 파일로 복원해 기존 미커밋 변경을 보존했다. 전체 EditMode/전체 PlayMode·실기기·플레이어 빌드는 이번 범위에서 검사하지 않았다. [검증 요약](verification-summary.json).
