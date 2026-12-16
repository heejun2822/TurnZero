# SF 메카 로비·인게임 UI

2026-12-11 / DEC-171 / R-UI-40

건메탈 바탕과 얇은 절삭 모서리 프레임을 공통으로 사용한다. 청록은 아군·선택, 앰버는 예약·시간, 적색은 상대 정보에 사용한다. 전투 중에는 기존 HUD 영역을 유지하고 숫자·아이콘·행동 설명이 먼저 읽히도록 구성했다.

![로비 실제 화면](lobby.png)

![인게임 실제 화면](battle.png)

1600×900 실제 Game View다. [영문 로비](lobby-en.png), [선택 해제](battle-unselected.png), [세로 로비](lobby-portrait.png), [세로 인게임](battle-portrait.png), [변경 전 로비](lobby-before.png)도 보존했다. 촬영 후 UI를 덧붙이지 않았다.

## 변경 내용

- 로비: 메카 초상과 실제 이름·최대 HP를 보여주는 5개 카드, 공개 지형과 바닥 색에서 생성하는 홀로그램 전장 미리보기, 팀별 장비 덱, 대비가 높은 시작 버튼.
- 인게임: 같은 패널·프레임·표시 색, 단일 행동 상태 테두리, 메인 AP/인벤토리 구분선, 36×36 설정/닫기 버튼. 캐릭터 상세는 선택했을 때만 표시하며 메인 창의 위치·크기를 유지한다.
- 상호작용: 기존 버튼/이벤트 참조와 키보드·마우스·터치 흐름을 재사용한다. 프레임·미리보기는 raycastTarget을 끄고, 로스터·선택 표시와 한국어/영어 전환은 기존 Render 경로로 갱신한다.
- 그래픽: 기존 256×256 행동 아이콘을 그대로 사용한다. 새 Surface/Frame은 64×64 9-slice, 전장 미리보기는 128×64이며 모두 POT 크기다. 미리보기에는 공개 지형만 사용한다.

## 적용·편집

Unity 메뉴 **TurnZero > Local Playtest > Apply mech UI skin**으로 기존 두 UI 프리팹에 재적용한다. 일반 씬 저작, 콤팩트 HUD 갱신, Cyberpunk 로비 갱신 경로에도 연결했다.

- 팔레트: [LocalUiPalette](../../../TurnZero/Assets/ProjectFiles/Scripts/Presentation/UI/LocalUiPalette.cs)
- 스킨·로비 배치·미리보기 저작: [LocalMechUiAuthoring](../../../TurnZero/Assets/ProjectFiles/Editor/Playtest/LocalMechUiAuthoring.cs)
- 선택 프레임·실제 로스터 수치·번역: [LocalBattleSetupView](../../../TurnZero/Assets/ProjectFiles/Scripts/Presentation/UI/LocalBattleSetupView.cs)
- 생성 그래픽: [MechSkin](../../../TurnZero/Assets/ProjectFiles/Art/UI/MechSkin)

기존 한국어/영어·시야 개선 작업을 포함한 작업본을 기준으로 적용했다. 적용 전 로비/인게임 프리팹은 [before](before)에 보존했다. ProjectPlan.md와 PlanTemplate.md는 수정하거나 Git에 추가하지 않았다.

## 검사

| 검사 | 결과 |
|---|---|
| 새 스킨 자산 | [3/3](asset-tests.json): 스프라이트 모서리·미리보기·입력 비간섭·주요 버튼 대비·HUD 구성 |
| 새 실행 검사 | [2/2](playmode-theme.json): 언어 전환·실시간 로스터·전장 선택·덱 변경·빠른 배치·고정 메인 창 |
| 전체 EditMode | [165/165](editmode.json) |
| 최종 스킨·언어 UI 재적용 | [4/4](asset-final.json): 언어 버튼 단일성·클릭 영역과 로스터 폰트 역할 포함 |
| 전체 PlayMode 첫 실행 | [92/94](playmode.json) |
| 다국어 독립 재검사 | [2/2](localization-playmode.json) |

전체 PlayMode의 한 실패는 숨긴 기존 로스터 문장 대신 새로 보이는 Unit summary 카드를 확인하도록 검사 참조를 갱신했다. 다른 실패는 외부 SyntyPackageHelper의 일반 정보 로그가 언어 전환 검사에 섞인 결과였다. 로그를 무시하도록 바꾸지 않고 해당 클래스의 두 항목을 다시 실행해 통과했다. 94개 고유 항목의 통과를 분리 실행으로 확인했다.

언어 UI 저작을 재적용하는 검사에서, 언어 버튼을 Localization이 찾는 Canvas 직속 자식으로 유지할 필요도 확인했다. 이를 반영하고 고정 클릭 크기와 Regular 로스터 본문 역할을 검증했다. 최종 [새 스킨 실행 검사 2/2](playmode-theme-final.json)도 다시 통과했다.

실제 모바일 기기의 성능·터치 감도와 실행 파일 빌드는 이번 범위에서 검사하지 않았다.

종료 시 1600×900·한국어 선택·LocalLobby 비변경·Play mode 종료·컴파일 오류 없음으로 복원했다. [에디터 상태](final-editor.json), [콘솔 상태](final-console.json). `graphify update .` 완료: 3615 nodes / 7901 edges. 기존 로컬 전용 기획 문서와 다른 미커밋 작업은 보존하며 이번 작업에서는 커밋하지 않았다.
