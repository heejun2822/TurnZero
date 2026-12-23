# 우클릭·Esc 취소 입력 — 2026-12-23

우클릭 빠른 이동을 제거하고 Esc와 같은 취소 입력으로 통일했다.

| 상태 | 결과 |
|---|---|
| 목표·이동 경로·포털 입출구 지정 중 | 지정/미리보기만 취소하고 캐릭터 선택 유지 |
| 지정 중이 아님 | 캐릭터 선택 해제 |
| 기존에 확정한 예약·예약 AP | 두 경우 모두 유지. 예약을 없애려면 T/대기로 교체 |
| 직접 드래그 도중 취소 후 버튼 해제 | 새 예약을 제출하지 않음 |
| UI 위·시뮬레이션 중 전장 우클릭 | 전장 취소/이동/배치 실행 안 함 |

이동은 Q/이동 버튼 후 타일 클릭 또는 선택 캐릭터의 현재 타일에서 왼쪽 드래그로 지정한다. 한글·영문 조작 도움말과 생성 도구도 갱신했다. 현재 규칙은 [DevelopmentPlan.md](../../../Project/DevelopmentPlan.md), 구조는 [GameArchitecture.md](../../../Project/GameArchitecture.md), 실행 기록은 [Verification.md 64장](../../../Project/Verification.md)에서 관리한다.

| 검사 | 최종 결과 |
|---|---|
| [로컬 플레이](smoke-final.json) | **32/32** 통과 |
| [표현](presentation.json) | **19/19** 통과 |
| [도움말 대조](help-validation.json) | 영어/한국어 CSV = 실제 테이블, 프리팹 기본 한국어 유지 |

실제 합성 마우스·키보드 이벤트로 지정 취소 → 선택 해제, 반복 우클릭/포털, 드래그 취소 후 해제·예약/AP 보존, UI 차단과 초기 배치 방지를 확인했다. 기존 이동·은신 경로·카메라·봇·로비 왕복과 AP 부족·공격/시야·부활 표시 회귀도 포함한다. [단일 재검사](cancel-final.json)는 같은 로컬 플레이 항목이므로 51개와 중복 합산하지 않는다.

최초 [로컬 결과](attempts/smoke-first.json)와 중간 단일 검사에는 새 fixture의 HoverCell 가정·버튼 상태 재사용·백그라운드 포커스로 인한 실패가 있다. 해당 테스트 입력과 검증 기준을 보완한 뒤 최종 두 fixture 전체를 다시 실행했다. 시도별 결과는 attempts에 보존했다.

[최종 편집기](final-editor.json)·[씬](final-scenes.json)은 LocalLobby 비변경·Play 정지·RunInBackground false다. [콘솔](final-console-details.json)의 현재 오류는 0, 기존 걷기 테스트의 AnimatorController 경고는 2건이다. 누적 로그 버퍼의 과거 검사 오류와 현재 groundTruth를 구분한다. [폰트 캐시 보존](font-cache-preservation.json)처럼 기존 미커밋 폰트 파일을 보존했고 별도의 게임 규칙·맵·패키지 변경은 없다.

전체 EditMode/전체 PlayMode·플레이어 빌드·실기기/물리 입력은 이번 범위에서 검사하지 않았다. [검증 요약](verification-summary.json).
