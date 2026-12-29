# 현재 인게임 구조

| 항목 | 내용 |
|---|---|
| Git 최초 확인 | 2026-10-22, eba3e9b |
| 직전 마지막 커밋 | 2026-10-23, ed5cc8a. 디렉터리 이전 포함 총 3개 커밋 |
| 현재 점검 / 갱신 | 2026-11-26, 모듈형 메카·스킨드 메시·애니메이션·초상화 반영 |
| 역할 / 관리 조건 | 현재 코드의 책임·호출 관계·명세 적용 지점. 구조 변경 시 갱신 |
| 게임 기준 / 차이 추적 | [DevelopmentPlan.md](DevelopmentPlan.md) / [Development.md](Development.md#2-명세와-현재-구현의-차이) |
| 이전 판본 | [재편 전 구조 문서](Archive/2026-10-28/GameArchitecture.md) |

## 1. 디렉터리와 책임

경로는 Unity 프로젝트 TurnZero를 기준으로 한다. 현재 로컬 씬은 Assets/ProjectFiles/Scenes/LocalBattle.unity다. 이전 프로토타입은 Assets/ProjectFiles/Prototype에 보관하며 기본 탐색·일반 검사에서 제외한다. 현행 Domain·Runtime·EditorTools는 이전 어셈블리에 의존하지 않는다. LocalGameContent.Model의 기본 프리팹 생성 폴백은 이전 캐릭터 프리팹을 참조하므로 해당 에셋은 보존한다.

| 위치 | 책임 / 주요 타입 |
|---|---|
| [Scripts/Domain](../TurnZero/Assets/ProjectFiles/Scripts/Domain) | Unity/UI를 참조하지 않는 상태·예약 검증·경로·관측·시뮬레이션. LocalBattleMatch, BattleCommands, BattleSimulation, BattleVisibility, Bots의 관측/후보/점수/계획 |
| [Scripts/Data](../TurnZero/Assets/ProjectFiles/Scripts/Data) | 캐릭터·장비·필드·경기 설정 SO를 일반 C# 규칙 데이터로 복사 |
| [Scripts/Application](../TurnZero/Assets/ProjectFiles/Scripts/Application) | BattleBootstrap 조합, BattleSession 경기/선택/시계 연결, BattlePlayback 공개 기록 재생, 씬 소유 BattleEvents, 경기 소유 BattleBotController |
| [Scripts/Input](../TurnZero/Assets/ProjectFiles/Scripts/Input) | BattleInput의 키보드·마우스·터치, UI/전장 입력 구분 |
| [Presentation/World](../TurnZero/Assets/ProjectFiles/Scripts/Presentation/World) | 타일맵 좌표·모델·경로·아이템·설치물·마지막 관측·효과 |
| [Presentation/Audio](../TurnZero/Assets/ProjectFiles/Scripts/Presentation/Audio) | BattleAudio의 턴 시작 사운드 재생 |
| [Presentation/Camera](../TurnZero/Assets/ProjectFiles/Scripts/Presentation/Camera) | LocalBattleCamera의 수동 조작·공개 큐 구도와 BattleCameraHitShake의 명중 반응 |
| [Presentation/UI](../TurnZero/Assets/ProjectFiles/Scripts/Presentation/UI) | LocalBattleHud의 카드·AP·인벤토리·모달·안전 영역 |
| [Editor](../TurnZero/Assets/ProjectFiles/Editor) | LocalPlaytestAuthoring 메뉴, LocalPlaytestBuilder 씬 조합, LocalFieldMapBuilder·LocalHudBuilder 저작, LocalGameContent 기본 에셋 |
| [Data](../TurnZero/Assets/ProjectFiles/Data), [Prefabs](../TurnZero/Assets/ProjectFiles/Prefabs), [Scenes](../TurnZero/Assets/ProjectFiles/Scenes) | 편집 가능한 경기/콘텐츠 데이터·세션 프리팹·씬 |
| [Tests](../TurnZero/Assets/ProjectFiles/Tests) | 현재 인게임의 EditMode·PlayMode 검증 |
| [Prototype](../TurnZero/Assets/ProjectFiles/Prototype) | 보관 구현·에셋. 기본 탐색/검사 제외, 이전 테스트는 TURNZERO_PROTOTYPE_TESTS로 명시적 활성화. [검사 범위](LocalPlaytest.md) |

External은 가져온 에셋, Resources는 런타임 로드용 공통 이미지다. 구조 조사 시 현재 게임 코드는 ProjectFiles부터 확인한다.

### 1.1. 네임스페이스와 어셈블리

현재 게임의 기본 네임스페이스는 TurnZero다. 폴더와 어셈블리로 책임·Unity 의존성·빌드 대상을 구분한다.

| 코드 | 네임스페이스 | 어셈블리 |
|---|---|---|
| Domain | TurnZero | TurnZero.Domain |
| 런타임·데이터·입력·표현 | TurnZero | TurnZero.Runtime |
| 에디터 저작 도구 | TurnZero.Editor | TurnZero.EditorTools |
| EditMode 검사 | TurnZero.Tests | TurnZero.Tests.EditMode |
| PlayMode 검사 | TurnZero.Tests | TurnZero.Tests.PlayMode |

기존 프로토타입의 어셈블리는 유지한다. 모든 어셈블리 이름을 고유하게 두며 현재 게임과 프로토타입의 동일 네임스페이스 내 타입 이름 충돌은 없다. asmdef와 스크립트의 meta GUID를 유지하고 SO·프리팹의 클래스 식별자도 함께 갱신했다.

### 1.2. 스크립트 배치와 공통 정의

```
Scripts/
  Domain/
    Definitions/    GameDefinitions, GameRules, ActionSpec, CharacterSpec, EquipmentSpec
    State/          MatchState, BattleUnit/Base/Structure, FireZone, GroundItem
    Commands/       BattleCommands, BattleOrder
    Grid/           GridCell, BattlePathfinding
    Simulation/     페이즈 실행·비용·이동·공격·장비·획득·부활·사망 경계·승패
    StatusEffects/  BattleStatusEffects, StatusEffect, StatusEffectDefinition
    Visibility/     BattleVisibility, BattleView, UnitObservation
    Timeline/       BattleTimeline, ResolutionStep, BattleCue
    LocalBattleMatch.cs
    TurnZero.Domain.asmdef
  Application/      LocalLobbySession, LocalSceneFlow, BattleBootstrap, BattleSession, BattleEvents, BattlePlayback
  Data/             LocalMatchSetup, Unity의 경기·캐릭터·장비·필드 설정 에셋 타입
  Input/            BattleInput
  Presentation/
    Audio/          BattleAudio
    Camera/         LocalBattleCamera
    UI/             HUD·카드·AP·레이아웃
    World/          타일맵·캐릭터·전장 표시

Editor/
  Playtest/         실행 메뉴·씬/HUD/필드 생성·기본 콘텐츠
  Fields/           필드 Inspector·브러시/팔레트 연계
```

[GameDefinitions.cs](../TurnZero/Assets/ProjectFiles/Scripts/Domain/Definitions/GameDefinitions.cs)는 공통 구조 상수·에셋 경로·불변 상태 효과 정의와 enum 9종을 한곳에 둔다. enum의 정수 값은 기존 직렬화 값과 행동 인덱스를 보존하도록 명시했다.

다른 클래스는 파일명과 주요 타입명을 맞춘다. GameDefinitions.cs의 공통 enum 모음은 여러 타입을 허용하는 예외다. 함수·테스트 내부 전용 상수는 사용처에 유지하며 밸런스 값은 GameRules/ScriptableObject에서 편집한다.

.asmdef 경계·네임스페이스·스크립트 meta GUID를 유지해 이동 전후의 씬/프리팹 참조가 같다. .NET 검사는 Domain 하위 폴더를 재귀적으로 포함한다. 프로토타입의 디렉터리와 코드에는 적용하지 않는다.

### 1.3. C# 서식 기준

현재 게임·에디터·테스트·보관 프로토타입과 코어 검사 실행기에 같은 가독성 기준을 적용한다. 공백 4칸과 Allman 중괄호, 명시적 타입, 선언당 변수 하나, 블록 형태의 메서드, 메서드 사이 빈 줄을 사용한다. 긴 조건·호출·초기화와 관련 처리 묶음은 줄바꿈/빈 줄로 구분한다. 간단한 속성과 람다식은 간결한 표현을 허용한다.

줄바꿈한 조건식·인자·메서드 체인은 기준 문장이나 호출보다 4칸 더 들여쓴다. 여러 줄 람다의 중괄호는 람다를 시작하는 호출 줄에 맞추고 본문은 4칸 더 들여쓴다. 화살표의 가로 위치나 기존 들여쓰기를 기준으로 추가 공백을 누적하지 않는다.

지속적인 작성 기준은 [AGENTS.md](../AGENTS.md), IDE 서식·타입·중괄호 안내는 [.editorconfig](../.editorconfig)에서 관리한다. 서식 정리 시 이름·공개 타입·직렬화 필드·특성·enum 값·문자열/수치를 유지한다. 외부 에셋과 Unity 생성 코드는 대상에서 제외한다.

## 2. 연결과 소유

```mermaid
flowchart LR
  Data[콘텐츠 SO] --> Lobby[LocalLobbySession]
  Lobby --> Setup[LocalMatchSetup 사본]
  Setup --> Flow[LocalSceneFlow]
  Flow --> Bootstrap[BattleBootstrap]
  Data --> Bootstrap
  Bootstrap --> Session[BattleSession]
  Session --> Match[LocalBattleMatch]
  Session --> Bot[BattleBotController]
  Bot --> Match
  Match --> Observation[BattleBotObservation]
  Observation --> Planner[BattleBotPlanner]
  Planner --> Candidates[BattleBotCandidates]
  Planner --> Scoring[BattleBotScoring]
  Planner --> Plan[BattleBotPlan]
  Plan --> Bot
  Match --> Commands[BattleCommands]
  Match --> Simulation[BattleSimulation]
  Simulation --> Timeline[BattleTimeline]
  Timeline --> Playback[BattlePlayback]
  Playback --> Events
  Input[BattleInput] --> Events[BattleEvents]
  HUD[HUD 컴포넌트] --> Events
  Events --> Session
  Session --> Events
  Events --> HudRoot[LocalBattleHud]
  HudRoot --> HUD
  Events --> World[LocalBattleWorld]
  World --> WorldViews[전장 View 컴포넌트]
  Events --> Camera[LocalBattleCamera]
```

- LocalLobby.unity가 빌드의 첫 씬이다. LocalLobbySession은 경기 코어를 생성하지 않고 필드·덱·모드 선택과 시작 검증을 관리하며, LocalBattleSetupView가 표시·버튼 구독을 담당한다. Awake에서 초기 바인딩한 뒤 Start 코루틴에서 씬 로딩 완료를 기다려 Changed를 알리고 전환 중 비활성화한 버튼을 갱신한다. 코루틴은 로비 오브젝트의 수명에 속한다.
- LocalSceneFlow는 설정 사본과 구성 SO 참조만 실행 중 보관하고 LoadSceneAsync(Single)로 전환한다. GameObject·BattleSession·이벤트 구독을 씬 사이에 유지하지 않는다. 전환 작업이 끝나기 전 중복 요청을 거부하고 Play 진입 시 정적 값을 초기화한다.
- BattleBootstrap은 설정 사본과 Inspector 참조를 조합하고 BattleSession이 배치부터 경기 수명을 관리한다. LocalBattle 씬을 직접 실행하면 기본 설정으로 수동 배치부터 시작한다.
- 로비 복귀 시 이전 씬의 세션·재생 코루틴·리스너가 정리되고 선택 설정만 남는다. 새 시작에는 새 경기와 봇을 만든다. 설정은 디스크에 저장하지 않는다.
- BattleEvents는 경기 씬에 속하는 요청/알림 채널이다. 정적 전역 버스로 다른 경기 리스너를 공유하지 않는다.
- 입력/HUD 요청은 세션을 거쳐 코어에서 검증한다. 뷰가 전투 상태를 직접 수정하지 않는다.
- BattleSession.CanAffordAction은 공개된 자기 AP·예약 합계·선택 캐릭터의 예약 환급으로 진입 예산을 확인한다. 버튼·키 입력·즉시 이동·경로 지정이 같은 기준을 사용하며 최종 예약 검증은 LocalBattleMatch.Queue에 남는다.
- 표시에는 플레이어별 BattleView와 관측 기록을 사용한다. 숨은 실제 상태를 디버그 스냅샷에서 가져오지 않는다.
- BattlePlayback은 공개된 재생 큐의 현재 행동 ID 집합을 관리한다. LocalActorsView가 세션을 통해 조회해 LocalActorView의 기존 발밑 선택 표시를 금색·확대·맥동으로 표시하며 경기 결과·선택 ID를 변경하지 않는다. 지속 효과·숨은 시전자·빠른 재생은 제외하고 재생 경계와 Reset에서 정리한다.
- 경기마다 SO에서 규칙/상태를 복사하며 실행 중 HP·AP를 원본 에셋에 저장하지 않는다.
- 봇 컨트롤러는 경기마다 생성한다. 정상 팀 View에서 복사한 자료로 준비 진입 때 한 번만 판단하고 화면 Player/RevealAll과 분리한다.
- 재시작은 경기 데이터·선택·시계·관측·봇 계획/실행 횟수를 초기화한다. 데이터 변경 후 새 경기에서 반영 여부를 확인한다.


### 2.1. 오브젝트별 View 구성

BattleView는 플레이어에게 공개할 정보를 담는 일반 C# 데이터다. GameObject에는 아래 MonoBehaviour를 붙인다. LocalBattleHud와 LocalBattleWorld는 각 컴포넌트에 같은 View를 전달하는 조합 역할을 맡고, 개별 텍스트·버튼·전장 표시는 해당 컴포넌트에서 관리한다.

| 오브젝트 | 컴포넌트 | 책임 |
|---|---|---|
| Game HUD | LocalBattleHud | HUD 컴포넌트 연결과 공통 상태·공개 큐 전달 |
| Match header / 화면 상단 중앙 | LocalMatchHeaderView | 독립 숫자 프레임의 턴 번호·별도 페이즈·관점/디버그 표시. 기지 HP는 별도 로스터 컴포넌트 |
| Timer | LocalTurnTimerView | 남은 시간을 읽어 표시 숫자가 바뀔 때 갱신 |
| Message and log | LocalBattleMessageView | 안내 메시지와 최근 전투 로그 표시 |
| Selection header | LocalSelectionView | 선택 캐릭터의 공개 초상·HP·상태·선택 해제. 중복 예약 문구 없음 |
| Action buttons | LocalActionButtonsView | 행동 선택 버튼과 비용·쿨다운·사용 가능 상태 |
| Action detail | LocalActionDetailsView / LocalActionDescription / LocalActionTextTooltip / LocalStatTooltip | 공통 3스펙·현재 사용 상태 / 정의 기반 문장형 효과 텍스트 / 본문 키워드와 공통 스펙의 호버·터치 툴팁 |
| Craft equipment popup / Equipment crafting | LocalEquipmentView | R/재료 슬롯에서 여는 제작 목록·재료·교체 확인 요청, R 버튼 하단 위치와 안전 영역 보정 |
| Own base / Enemy base | LocalBaseStatusView | 공개 가능한 기지 HP·아이콘·체력 바 표시 |
| World reserved commands | LocalOrderMarkersView | 아군 예약 아이콘/비용을 실제 모델 위 화면 좌표에 투영 |
| Replace equipment | LocalEquipmentConfirmationView | 장비 교체 확인·취소 처리 |
| Local test toolbar / Ready | LocalBattleToolbarView / LocalReadyButtonView | 관점·재생·타이머·가이드·로비 복귀 / 준비·해제 요청 |
| Lobby HUD / Match setup | LocalBattleSetupView | 로비의 필드·장비 덱·모드 선택과 경기 시작 요청 |
| Controls guide / Match result / Turn banner | LocalBattleHelpView / LocalBattleResultView / LocalTurnBannerView | 도움말 / 경기 결과·로비 복귀 / 턴 시작 안내 |
| World | LocalBattleWorld | 전장 컴포넌트 연결과 좌표·선택 조회 제공 |
| Field / 20 x 30 | LocalTileHighlightsView + LocalFieldMap·LocalTileView | 공용 600칸 배치와 선택 맵의 지형·시야·행동 범위 표시 |
| Characters and bases | LocalActorsView + 기존 LocalActorView | 캐릭터·기지·관측 기억·겹침 배치·이동 큐 표시 |
| Mech model | LocalActorAnimation + LocalMechTracks | 다리·무기 Animator의 공개 행동 재생, 시각적 방향, 사망 외형 수명 / 이동 거리 기반 궤도 표현 |
| Planned path | LocalPathView | 재사용 버퍼로 예약·미리보기 경로 표시 |
| Items, structures and effects / Field markers | LocalWorldMarkersView | 아이템·설치물·지속 지대와 관측 기억 표시 |
| World device model | LocalWorldMarkerView | 표면 재질을 보존하고 가동등·관측 상태·라벨 표시 |
| Items, structures and effects / Battle effects | LocalBattleEffectsView | 공개 투사체·피격 범위 재생과 재시작 시 정리 |

LocalRosterCard는 번호·선택 테두리·정사각형 초상·관측 경과·공개 HP·예약 행동 행을, LocalApPanel은 사용 가능/예약 수치·단일 눈금 AP 게이지와 2×4 정사각 인벤토리를 담당한다. LocalMatchHeaderView와 LocalTurnTimerView는 메인 창과 독립된 상단 경기 상태 패널에 턴·페이즈·시간을 표시한다. LocalHudLayout은 안전 영역 안에서 장식이 돌출되는 폭을 포함해 여백을 맞추고, 좁은 화면에서는 타이머·상대 로스터·전투 기록을 위에서부터 순서대로 배치한다. AP 창과 상세 창은 같은 열의 높이를 나눠 쓴다. 편집 모드에서 매 프레임 씬을 수정하지 않으며 저작 도구가 RefreshLayout을 명시 호출한다. 버튼 리스너는 각 패널이 등록·해제하며 HUD 재연결 때 중복 등록하지 않는다. 초기 비활성 팝업도 루트가 참조하고 Render한다.

BattleSession.View는 경기 Revision, 재생 Revision, 관점, 디버그 공개 여부가 같으면 표시 데이터를 재사용한다. 선택·호버·경로 미리보기 갱신은 기존 데이터를 공유하고, 예약·제작·준비·배치·턴 전환·재생 피해/시야 변화는 새 데이터를 만든다. 현재 시간은 SecondsLeft로 따로 읽으며 타이머 Update에서는 전체 View를 요청하지 않는다. 공유 View의 컬렉션과 캐릭터 상태는 표시 코드에서 수정하지 않는다.

새 경기 변경 경로를 추가할 때 LocalBattleMatch.Revision을 갱신하고, 재생 중 Display를 바꿀 때 BattlePlayback의 Refresh 경계를 사용한다. 이전/이후 재생 기록의 가변 컬렉션을 View 캐시와 공유하거나 시야 밖 실제 상태로 대체하지 않는다.

LocalHudBuilder.WireViews와 LocalPlaytestBuilder.WireWorldViews가 기본 연결을 만들고 LocalCompactHudAuthoring이 기존 HUD 오브젝트를 재배치·연결한다. Apply compact in-game UI 메뉴는 전체 전장/씬을 재생성하지 않고 세션 프리팹의 HUD를 갱신한다. 기존 전장·모델 참조를 유지한다.

LocalHudIcons.asset은 HudIcon enum 순서의 16개 Sprite를 공유한다. 원본은 Art/UI/Icons의 256×256 PNG이며 버튼·로스터·전장 예약·AP가 같은 참조를 사용한다. 코드 판정은 아이콘이나 UI 오브젝트를 참조하지 않는다.

LocalUiPalette는 로비·HUD의 건메탈/회색 기본 표면·청록 주요 버튼·백색 UI 포커스와 아군/예약/위험의 의미색을 구분해 공유한다. LocalActionButtonsView는 지정 중에는 백색, 확정 예약에는 앰버를 적용하고 LocalBattleSetupView는 선택 전장의 프레임과 글자를 백색으로 갱신한다. 팀·전장 사거리·AP의 의미색은 변경하지 않는다. LocalMechUiAuthoring은 기존 View와 버튼 참조를 유지하며 두 UI 프리팹에 절삭 프레임·패널·글자 위계와 로비 배치를 적용한다. 공용 프레임과 전장 미리보기의 경로는 [UI 에셋 구성](#ui-layers)을 따른다. LocalBattleSetupView의 fieldFrames·characterLabels는 선택 표시와 실제 로스터 수치·번역을 갱신한다. 프레임·미리보기는 raycastTarget을 끄며 전투 입력/규칙에 관여하지 않는다. 일반 저작·콤팩트 HUD 갱신·로비/기본 맵 재생성 경로도 같은 스킨을 재적용한다.

LocalInlineIconAuthoring은 같은 원본 PNG를 1024×1024 아틀라스와 LocalInlineIcons TMP SpriteAsset으로 묶는다. LocalCompactHudAuthoring이 프리팹 본문에 연결하며 원본 Sprite 임포트 설정은 바꾸지 않는다. LocalActionDescription은 ActionSpec·CharacterSpec·EquipmentSpec·상태 정의에서 문구를 만들고, LocalActionDetailsView는 공통 수치/공개 범위/현재 사용 상태만 연결한다. LocalActionTextTooltip은 TMP link 영역의 마우스 호버·터치 토글과 설명 변경/비활성화 시 닫기를 담당한다. 본문은 고정 글자 크기와 ScrollRect/RectMask2D를 사용해 긴 장비 설명이 메인 창을 밀지 않는다. 전투 판정·예약·쿨다운은 UI에 의존하지 않는다.

BattleEvents.TargetCancelRequested는 BattleSession의 지정 상태만 정리하며 Match.Queue를 호출하지 않는다. SelectionClearRequested도 예약을 유지한다. T/대기는 기존 Queue를 통해 예약 예산을 해제한다. R 미장착은 CraftMenuRequested로 UI 선택창을 열고 실제 제작은 기존 CraftRequested와 교체 확인을 사용한다. 최초 미관측 최대 HP는 캐릭터 정의에서 표시하며 숨은 실제 MatchState를 조회하지 않는다.


전장 HP는 LocalActorHealthView가 각 LocalActorView 하위 World HP Canvas의 빌보드·번호 프레임을 담당한다. LocalHealthBarView는 기존 HP/피해 Image의 앵커와 색·표시 상태를 갱신한다. LocalHealthBarTicks는 HP 1당 같은 간격의 고정 눈금 메시만 그린다. 최대 HP나 크기가 바뀔 때만 눈금을 갱신하며 칸마다 GameObject를 만들지 않는다. 숨은 실제 상태를 읽지 않고 LocalActorsView가 전달한 현재 공개 유닛만 사용하며 잔상/기지의 추가 HP 바는 숨긴다. GraphicRaycaster와 물리 콜라이더를 추가하지 않아 모델/타일 입력을 가로채지 않는다. 중첩은 타일 안의 격자 위치 분산이며 모델 배율은 1을 유지한다. LocalOrderMarkersView는 캐릭터 발 위치를 화면 좌표로 바꾸고 아래에 여백을 더해 작은 예약 배지를 배치한다. 번호는 HP 바 왼쪽 프레임, 활성 상태는 바 위에 표시하며 HP 바는 2.16×0.3 월드 단위이며 모델 크기는 바꾸지 않는다.

LocalEquipmentView는 안전 영역 아래의 작은 팝업을 R 버튼의 월드 모서리에 맞춘다. 팝업이 열린 동안 LateUpdate에서 화면 크기/레이아웃 변화에 맞춰 위치를 보정하며 전체 화면 암막은 두지 않는다. 선택 변경·준비 잠금/재생 진입·선택 해제 시 기존 Render 경계에서 닫는다. 실제 제작/교체 확인은 기존 이벤트를 사용한다.

LocalCharacterPortraitAuthoring은 현재 모델 프리팹을 독립 PreviewRenderUtility에서 256×256으로 촬영해 Art/UI/Portraits에 저장하고 CharacterDefinition.Portrait을 갱신한다. 프리뷰·이미지는 finally에서 정리한다. 모델 저작/전체 생성 뒤 같은 경로를 호출하며 LocalGameContent도 새 경로를 우선 사용한다. 로스터와 선택 상세는 동일한 정의를 참조한다. LocalTileView는 기존 Sight 값만 받아 현재/탐색/미탐색의 색 대비를 강화하며 BattleVisibility나 관측 기억을 수정하지 않는다.

LocalWorldMarkersView는 포탈 입구·출구·시야 관측기의 별도 프리팹을 고르고 공개된 BattleView의 상태만 LocalWorldMarkerView에 전달한다. LocalWorldMarkerView는 본체와 가동등의 Renderer를 분리해 아틀라스 재질을 유지하고, 미관측 상대 장치의 광학 효과를 끈다. 실제 건설/획득/가동 판정은 코어에 남는다. LocalWorldPropAuthoring은 소품·기지·아이콘·참조를, LocalFieldDressingAuthoring은 외곽의 생성 자식을 갱신한다. 장식의 충돌체는 제거하고 기지의 기존 클릭 콜라이더는 유지한다.

LocalActorView는 MeshRenderer와 SkinnedMeshRenderer를 공통 Renderer 배열로 관리한다. LocalActorsView는 공개된 이동/발사 큐만 LocalActorAnimation에 전달한다. 모델의 Animator는 루트 모션을 끄고 unscaled time으로 재생하며 위치 판정은 읽거나 수정하지 않는다. 지속 지대의 반복 피해와 공격자가 보이지 않는 발사는 무기 애니메이션을 새로 시작하지 않는다. 잔상의 Animator는 비활성 상태로 유지한다.

공개 사망을 관측한 기존 활성 모델은 콜라이더가 꺼진 임시 외형으로 분리해 넘어짐을 재생한다. 실제 액터와 HP·선택 표시는 즉시 숨긴다. 임시 외형은 unscaled time으로 제거하고 재배치/부활/씬 종료에서도 정리한다. 단순 시야 이탈은 사망으로 해석하지 않는다. 로스터 사망·같은 페이즈의 공격 보장·부활 판정은 기존 코어에 남는다.

LocalRosterCard는 공개 사망 여부에 따라 초상화/HP 밝기와 빨간 X를 갱신한다. LocalActionButtonsView는 생존 시 원래 다섯 버튼, 사망 시 첫 버튼을 영역 전체의 부활 버튼으로 재사용한다. 같은 턴 사망·적 팀·준비 잠금에는 조작을 막으며 부활 후 기존 레이아웃으로 돌아간다.

BattleSession.Submit은 예약 성공에만 지정 상태·미리보기·포털 임시값을 정리한다. 입력 계층은 그 이후 모델 클릭을 새 선택으로 처리한다. 실패와 포털 입구의 중간 단계는 유지한다.

### 2.2. 반복 입력·표시 경로의 할당 관리

프레임 입력과 반복 표시 경로에는 불필요한 LINQ 조회·정렬·중간 컬렉션 생성을 피한다. 초기화·에디터·작은 고정 목록은 가독성을 함께 고려한다. 전투 실행 순서를 보장하는 정렬과 기록/관측의 독립 복사본은 성능 정리 때문에 생략하지 않는다.

| 경로 | 현재 처리 |
|---|---|
| BattleInput.Update | 활성 터치의 앞 두 좌표를 직접 읽고 키 배열을 재사용한다. 휠 변화가 있을 때만 추가 UI 판정을 한다. |
| BattleInput.OverUI | EventSystem이 바뀔 때 PointerEventData를 만들고 이후 재사용한다. 기존 hits 버퍼에서 Canvas 여부를 조기 반환한다. |
| BattleSession.PreviewPath | 호출자 버퍼의 값을 복사하되 기존 표시 버퍼는 재사용한다. 내용이 같은 요청에는 Changed를 다시 보내지 않는다. |
| BattleView 조회 | 관측 유닛·기억·예약을 직접 조회하고, 겹친 타일 선택은 자기 팀·ID 순서와 순환을 유지하며 정렬 목록 없이 다음 대상을 찾는다. |
| LocalTileHighlightsView | 예약 위치·교환 대상·미리보기 위치를 재사용 HashSet에 한 번 모은 후 타일별 Contains로 표시한다. |
| 경로·시야·기지 판정 | 인접 방향 배열을 재사용하고 단순 필터/존재 확인을 반복문으로 처리한다. 경로 동률 기준과 숨은 기지·은신·정찰 규칙은 유지한다. |
| 비활성 설정 패널 | 경기 중에는 덱·필드·로스터 텍스트를 다시 만들지 않는다. 설정 화면에서는 로스터 문자열을 한 번 만들어 공유한다. |

PathPreview와 타일 조회용 버퍼는 일시 표시 자료이며 경기 기록에 넘겨 공유하지 않는다. BattleVisibility의 View 복사, 딕셔너리 관측 기억을 제거하기 전의 안전한 스냅샷, 페이즈/공개 큐 정렬은 필요한 데이터 수명과 순서를 유지한다. 전체 프레임의 GC가 0이라는 의미는 아니며 실제 CPU/GC 개선량은 목표 기기에서 프로파일링한다.

## 3. 판정과 재생의 현재 연결

LocalBattleMatch가 경기 상태를 소유한다. 예약은 BattleCommands로 검증하고, BattleSimulation은 복사한 상태에 행동 페이즈 0~4를 실행한다. 판정에는 프레임 시간이나 화면 시점을 사용하지 않는다.

| 타입 | 한 문장으로 설명한 책임 |
|---|---|
| LocalBattleMatch | 편성·배치·준비·예약을 받아 경기 상태와 턴 수명을 진행한다. |
| BattleCommands | 현재 상태와 규칙에서 예약 명령의 유효성과 비용을 계산한다. |
| BattlePathfinding | 허용된 타일을 이용해 고정 순서의 최단 경로와 도달 영역을 계산한다. |
| BattleSimulation | 행동 페이즈별 실행 순서와 턴 마무리를 조합한다. |
| BattleCosts | 실제 행동 시작 시 AP와 해당 행동의 재사용 턴을 반영한다. |
| BattleRevival | 페이즈 0에서 유효한 부활 명령과 도착 접촉을 실행한다. |
| BattleMovement | 같은 페이즈의 전체 이동을 공통 스텝으로 확정하고 포털·접촉을 집계한다. |
| BattleCombat | 유효 공격과 유지 지대의 적중을 수집하고 피해·공격 효과를 적용한다. |
| BattleEquipment | 공통 시작 상태에서 교환·설치 경합을 검증하고 유효 장비 행동을 실행한다. |
| BattleItems | 실제 도착 접촉의 팀별 지급과 제작 재료의 생성 후보·추첨을 처리한다. |
| BattlePhaseCompletion | 페이즈 종료에 캐릭터 사망·설치물 유효화·포털 완성을 확정한다. |
| BattleVictory | 기지 파괴와 생존 인원 조합으로 승패를 판정한다. |
| BattleStatusEffects | 효과 정의에 따라 부여·대기·활성·갱신·만료·전체 해제를 처리한다. |
| BattleVisibility | 현재 시야와 관측 기억으로 플레이어에게 공개할 정보를 계산한다. |
| BattleTimeline | 판정 단계의 이전·이후 상태와 큐를 순서대로 보관한다. |
| ResolutionStep | 해당 시점에 공개할 큐를 추리고 공격별 표시 상태를 재구성한다. |
| BattleSession | 씬 요청·선택·로컬 시계와 경기·재생의 연결을 관리한다. |
| BattlePlayback | 공개 큐의 재생 시간·동시 이동·순차 공격·표시 상태를 진행한다. |

GameRules·ActionSpec·CharacterSpec·EquipmentSpec은 규칙 데이터다. MatchState·BattleUnit·BattleBase·BattleOrder·BattleStructure·FireZone·GroundItem·StatusEffect는 경기별 상태이며 복사 시 가변 컬렉션도 분리한다. BattleView·UnitObservation·BattleCue는 공개 표시와 기록에 사용하는 자료다. 클래스는 주요 타입과 파일명을 맞추며 공통 상수·enum은 GameDefinitions.cs에 모은다.

**판정과 표시의 경계**

- 부활은 0, 이동·공격·장비는 지정 페이즈에 실행한다. 같은 페이즈 이동은 모든 위치를 확정한 뒤 관측한다.
- 일반 도착·포털 입구·출구 접촉을 같은 이동 스텝에 합쳐 먼저 팀별 수령을 결정하고 실제 아이템을 제거한다.
- 공격은 유효한 명령과 적중을 먼저 수집하므로 같은 페이즈에 HP 0이 되어도 이미 유효한 공격을 보장한다.
- HP 0 캐릭터는 DefeatPending 동안 재생에 남고, 페이즈 종료에 장비 파괴·쿨다운 초기화·처치 보상 적립을 확정한다. AP 지급은 턴 마무리에 한다.
- 유지 지대는 생성 포함 SkillDuration 동안 유지하며 이후 턴의 원래 스킬 페이즈에 자동 발동한다.
- 설치 직후 기록의 Active는 false다. 종료 단계에서 유효화하고, 포털은 정해진 턴의 페이즈 4 종료에 Completed가 된다.
- BattlePlayback은 같은 이동 스텝의 큐를 같은 프레임에 보내며, 공격·교환은 자기 팀 → 상대 팀 번호순으로 재생한다. 유지 지대는 해당 소유 팀의 일반 공격보다 앞선다.
- 적 이동의 숨은 끝점과 공격의 숨은 발사 위치·대상 피해를 공개 큐에서 가린다. 관측된 공격의 중심은 실제 좌표를 유지하고 전체 기하범위를 안내한다. VisibleCells는 실제 관측 효과/피해용으로 따로 유지한다. 공개 큐가 없는 이동 스텝은 카메라 전환과 재생 대기를 만들지 않는다.
- 공개 HP는 공격별로 갱신하고 최종 사망은 페이즈 종료 기록에서 갱신한다. 화면 재생은 실제 판정을 다시 실행하지 않는다.
- 시뮬레이션 재생을 마치면 임시 공격 시야를 정리한다. 경기 종료와 다음 턴 진입에 같은 경계를 적용한다.
- 사망은 전역 공개하되 숨은 사망 위치를 새로 전달하지 않는다. 숨은 부활은 재관측 전까지 기존 사망 기록을 유지한다.
- 아이템·적 설치물은 관측 기억을 별도로 보관한다. 시야 밖 획득/파괴로 회색 기억을 갱신하지 않는다.

ActionSpec.Priority와 BattleCommands.Priority의 기존 코드 식별자는 직렬화/호출 호환을 위해 유지하며 의미는 **행동 페이즈**다. BattlePhase는 경기의 큰 턴 단계를 나타낸다. 쿨다운은 ReadyOn의 재사용 가능 턴으로 저장하고 UI에서 현재 턴과의 차이를 표시한다.

### 3.1. 페이즈 안내와 명중 반응

BattlePlayback은 현재 페이즈·안내 중 여부와 공개 큐의 예고/실행/결과 시간을 관리한다. BattleSession은 그 표시 상태를 제공하고 LocalTurnBannerView와 LocalMatchHeaderView가 안내·현재 페이즈를 표시한다. 공개할 행동이 없는 페이즈는 안내·대기를 생략하되 상태는 반영한다. 표시 제목은 PHASE 번호만 사용한다. 각 페이즈의 첫 공개 이동 스텝은 ActionLeadSeconds 동안 구도를 준비하고, 보이는 연속 이동 스텝은 공통 절대 시각을 사용해 도착 상태를 반영한 즉시 다음 스텝으로 연결한다. 스텝 끝의 프레임 대기를 누적하지 않는다.

LocalBattleSession 프리팹의 CinemachineBrain은 Manual Camera와 Playback Camera의 우선순위를 따라 블렌드한다. BattlePlayback은 연속 이동마다 시작 시점의 공개 뷰와 프레이밍에 사용할 경로를 한 번 전달한다. MovementCameraFraming은 줌아웃 상한 안에서 구도를 고른다. LocalBattleCamera가 구도를 유지하고 CinemachineFollow가 위치 전환을 감쇠한다. 수동 중에도 최신 자동 구도를 저장해 C 또는 AUTO CAMERA 요청에 사용한다. LocalBattleCameraAuthoring에서 프리팹의 블렌드·감쇠 기본값을 지정한다.

공격/스킬은 실행 시간의 중간에 공개된 큐의 실제 감소 가능한 HP를 집계하고 ApplyCue로 피해를 반영한다. 감소량이 있을 때만 BattleEvents.HitRequested를 발행한다. 활성 카메라의 BattleCameraHitShake가 Cinemachine 파이프라인에서 감쇠하는 위치 오프셋을 적용한다. 수동 카메라는 화면에 들어온 대상에 반응한다. 재생 완료·빠른 재생·새 경기·비활성화 때 반응을 정리한다.

BattlePlayback은 이동 스텝이 끝난 뒤 각 플레이어에게 보인 출발점과 도착점만 BattleMovementTrace로 저장한다. 빠른 재생도 같은 기록을 만든다. LocalPathView는 준비 단계의 예약 경로를, LocalMovementHistoryView는 종료 후 준비 단계에서 선택한 캐릭터의 이전 기록만 그린다. 재생 중에는 둘 다 숨긴다. 연속된 공개 끝점을 단일 LineRenderer로 모아 코너를 연결하고 부분 관측·포털·불연속 좌표에서는 끊는다. 초기화는 다음 재생 시작과 새 경기에서 처리한다.

LocalBattleWorld의 포인터 조회는 현재 모델의 충돌을 먼저 확인하고 활성 상태인 마지막 관측 모델의 렌더러 영역을 검사한다. BattleInput은 결과의 ID를 준비 단계 선택에, 타일을 행동 지정에 사용한다. 실루엣의 선택 상세·이동 경로는 같은 관측자 뷰에서 조회한다.

DEC-185에 따라 BattleInput.CancelInput이 Esc와 전장 우클릭의 제스처 정리를 공유한다. Armed 또는 진행 중인 캐릭터 경로 드래그를 기준으로 지정 취소/선택 해제를 구분하고, 먼저 누름·드래그·경로 버퍼를 비워 취소 뒤의 버튼 해제가 명령을 제출하지 않게 한다. 기존 BattleEvents.CancelTarget/ClearSelection을 호출하므로 확정 예약과 AP는 변경하지 않는다. Tile 이벤트는 좌표만 전달하며 빠른 이동 분기를 두지 않는다. UI 위·재생 중 우클릭은 전장 입력으로 소비하지 않고 초기 배치에서도 Tile을 호출하지 않는다.

LocalMatchSetup이 양 팀이 공유할 맵 선택을 보관한다. FieldDefinition의 TerrainMap은 GameObject Brush로 배치한 3D 타일 프리팹을 보관한다. FieldTerrainCell은 프리팹의 지형 종류를 나타내며 FieldDefinition이 저장된 로컬 위치를 셀 좌표로 변환해 경기별 GameRules를 구성한다. FieldPalette 하나에 세 맵의 바닥·중립 바닥·낮은 장애물·벽 프리팹을 모은다. LocalTileHighlightsView와 LocalTileView가 전투 화면에 선택 맵의 지형을 표시한다. BattleTerrain은 타일 중심 사이의 벽 교차를 시야와 피해 범위 확산에 적용한다. BattleCombat.CanTarget은 전장 경계·맨해튼 사거리만 검사하고, IsInEffectArea/EffectArea는 지정 중심에서 각 효과 타일까지의 벽 차단을 추가한다. 예약 UI·피해·임시 시야·효과 재생·봇이 각각 같은 지정/범위 판정을 사용한다. 실행은 예약 중심까지의 벽 검사 없이 진행하며, 기존 BlockedByWall 큐와 벽 명중 전용 재생 분기는 제거했다. 경로 탐색·배치·부활·생성 후보도 같은 지형을 읽는다.

BattleConfiguration.Fields의 배열 순서는 로비 버튼 순서이며 새 LocalMatchSetup의 MapIndex 0이 기본 선택이다. 현재 Cyberpunk Depot를 첫 번째로 둔다. CyberpunkCityAuthoring은 Courtyard 원본을 에셋 경로로 찾고 재생성 후 같은 기본 순서를 적용한다. 기존 맵의 장식·표현 검사는 선택 배열의 앞 세 항목을 가정하지 않는다.

FieldDefinition의 FieldAppearance는 데크 메시와 지형·외곽 프리팹을 지정한다. LocalTileView는 기존 타일 충돌체와 범위 윤곽을 사용하며, 선택된 메시와 지형 프리팹에 관측 상태를 표현한다. LocalFieldMap은 선택된 외곽 프리팹의 수명을 관리한다. 전장 재생성 도구는 기존 공용 Tile 프리팹의 저작 상태를 사용한다.

FieldAppearance의 선택적 DeckMaterial·BaseModel·Item·PortalEntrance·PortalExit·Beacon은 맵별 표현을 지정한다. LocalTileView는 원래 데크 재질을 보관해 다른 맵으로 돌아갈 때 복원하며, LocalActorsView와 LocalWorldMarkersView는 Unity의 null 비교로 빈/소멸한 참조를 판별해 기존 공통 모델을 사용한다. 모델은 초기 단계 외에도 참조가 달라진 경우 교체한다. UsePaintedModels가 false이면 논리 지형 데이터만 읽고 기본 타일의 외형을 해당 맵의 메시/재질로 바꾼다. Cyberpunk 비교 맵은 true로 두고 64개 장애물의 연결형 모델을 저작해 기존 painted 타일 경로로 복제한다. 연결 판정은 에디터 저작 시에만 계산한다. LocalTileView는 여러 재질의 기본색을 각각 보존하며 관측 틴트를 재질 슬롯별로 적용한다. 판정 셀·충돌체·시야 공개 규칙은 표현 선택과 분리한다.

새 경기에서는 LocalFieldMap이 저장된 3D 타일을 전투용 Grid에 배치하고 이전 타일 오브젝트를 정리한다. LocalTileView는 프리팹에 저작된 메시·지형 모델에 시야 상태와 선택 표시를 적용한다. 배치에서 비어 있는 칸은 맵의 기본 외형을 사용한다.

FieldAppearance의 선택적 PortalEntranceEffect·PortalExitEffect는 맵별 완성 포털의 작동 VFX를 지정한다. LocalBattleStateEffects는 해당 참조를 Unity null 비교로 확인하고 없으면 공용 BattleEffectLibrary의 기존 프리셋을 사용한다. Cyberpunk 패드용 프리팹은 기존 Synty 프리셋을 자식으로 둔 수평 래퍼이며 LocalParticleEffect의 관측 마스크·수명·제거를 그대로 사용한다. 설치 중 프리셋과 게임 규칙은 변경하지 않는다.

LocalActorView는 기지 모델을 교체할 때 원래 HP 문구 높이를 보관하고 모델 경계의 윗면 + 0.35와 비교해 더 높은 위치에 배치한다. 낮은 모델로 돌아오면 보관한 저작 높이와 새 경계로 다시 계산한다. 캐릭터 상태 문구와 전투 판정은 이 보정 대상이 아니다.

LocalBattleEffectsView는 같은 실행 시간 전반에 투사체를 이동시키고 명중 시점에 범위 효과를 표시한다. 숨은 공격자는 투사체를 생략하고 같은 명중 시점까지 기다린다. 빠른 재생에서는 표현 대기와 흔들림을 생략하며, 재시작/씬 종료 시 기존 세션의 코루틴·이벤트 수명을 따른다. 기본 표현 수치는 DevelopmentPlan.md 5.6.1과 BattleConfiguration에서 관리한다.

## 4. 기능별 수정 지점

| 명세 시스템 | 주로 확인할 코드 |
|---|---|
| 편성·턴·예약 | LocalBattleMatch, BattleCommands, BattleSession, BattleConfiguration |
| 비용·사망·부활·승패 | BattleCosts, BattlePhaseCompletion, BattleRevival, BattleVictory |
| 이동·획득·설치 | BattlePathfinding, BattleMovement, BattleItems, BattleEquipment |
| 공격·지대 | BattleCombat, FireZone, CharacterSpec |
| 상태 효과 | GameDefinitions의 불변 효과 정의, StatusEffectDefinition, StatusEffect, StatusEffectKind, BattleStatusEffects |
| 시야·정보 공개 | BattleVisibility, UnitObservation, ResolutionStep, BattleView |
| 재생·카메라 | BattlePlayback, BattleEvents, LocalBattleCamera |
| 입력·HUD·월드 | BattleInput, LocalBattleHud/World의 조합 루트와 2.1의 오브젝트별 View |
| 데이터·씬 저작 | Character/Equipment/FieldDefinition, BattleConfiguration, LocalPlaytestBuilder, LocalFieldMapBuilder, LocalHudBuilder |
| 요구사항/검증 | Development.md의 PT·R 추적, Verification.md의 TC와 실행 증거 |

입력은 대상과 의도를 전달하고, Domain이 적법성을 판정한다. 표현은 BattleView와 공개 큐만 소비한다. 저장·계정·온라인은 아직 구현 범위에 넣지 않았다. 하나의 구현을 감싸기 위한 인터페이스나 생성 계층은 추가하지 않았다.

씬의 MonoBehaviour GUID와 기존 직렬화 참조를 유지했다. 세션 종료 시 요청 구독과 재생 코루틴을 정리하고, 월드·카메라·HUD는 자신의 구독·연출 수명을 정리한다. 기본 에셋 생성, 씬 조합, 필드 저작, HUD 저작은 각각 별도 클래스로 둔다.

현재 차이 목록은 Development.md에 관리한다. 구조 변경 시 이 문서의 책임·호출 관계를 함께 갱신한다.

## 5. 확장 경계와 관리

전투 효과는 `BattleConfiguration.Effects → BattleEffectLibrary`의 에셋 참조를 사용한다. `CharacterBattleEffects`는 5종의 이동·포구·투사체·착탄·스킬·사망·부활 프리셋을 묶는다. `LocalBattleEffectsView`는 공개된 큐·실제 피격 이벤트를 재생하고, `LocalBattleStateEffects`는 공개 상태의 변화와 반복 효과를 동기화한다. `LocalActionFeedback`은 전체 기하범위 메시/외곽선/중심과 피해 숫자만 표현한다. 범위는 BattleVisibility.Area로 필드 경계만 제한하고 전용 재질의 깊이 검사를 Always로 설정해 벽 위에서도 표시한다. 실제 입자는 기존 VisibleCells 마스크를 사용한다. `LocalParticleEffect`는 입자와 보조 표시 인스턴스의 실시간 수명·추적·선택적인 픽셀 셀 마스크를 소유한다. 이 계층은 전투 상태나 피해 판정을 수정하지 않는다.

피해 숫자는 실행 직전의 공개 대상 스냅샷과 실제 HitRequested를 연결한다. BattlePlayback은 피해 적용/뷰 갱신 후 모든 공격의 ImpactRequested(공개 피해 합계 포함)를 발행하고, 양수 피해일 때만 기존 HitRequested를 발행한다. 착탄·범위 색상과 유지 시간은 이 판정 이벤트를 기준으로 시작한다. 범위는 판정을 기다리는 동안 사라지지 않으며 빠른 재생/취소에는 함께 정리된다. 타일별 입자 폭발을 다수 생성하는 대신 범위 안내와 중앙 착탄/실제 피격 대상 효과를 사용한다.

사망 갱신으로 모델이 숨겨져도 공개된 피격 위치에 피해 숫자를 표시한다. 알려진 대상은 남은 HP를 넘지 않는 손실량, 처음 드러난 대상은 공개된 명중 피해값을 쓰며 이전 HP를 역산하거나 표시하지 않는다. 행동·HP 변화·격파 문구와 결과 연결선/원은 만들지 않는다. LocalActorHealthView는 기존 눈금 바와 왼쪽 번호 프레임을 함께 표시하고 LocalActorsView는 공개된 유닛의 현재 턴 활성 상태만 ROOT·STEALTH로 조합하고 LocalActorView의 기존 Unit label로 HP 바 위에 표시한다. 효과 시작 전·해제 후 문구는 숨기며 숨은 유닛의 실제 상태를 읽지 않는다. 몸체의 `_HitFlash`는 LocalActorView가 짧게 적용·해제하고 기존 팀 색·은신 속성을 유지한다. 빠른 재생·Clear·시점 전환·씬 종료에는 보조 메시/재질/텍스트도 함께 정리한다. 이동·전환·발사와 재생 대기는 실제 시작 시각으로 계산한다.

`LocalBattleEffectAuthoring`은 Synty 원본을 중첩 참조한 프로젝트 프리셋을 만들고 `BattleParticleMaterialAuthoring`은 원본 텍스처를 사용하는 관측 마스크용 재질을 생성한다. 원본 에셋은 덮어쓰지 않는다. 목록·상황별 표현·저작 메뉴는 [WorldAssets.md](WorldAssets.md#synty-전투-이펙트--2026-12-05)에 관리한다.

- 온라인의 권위·복구 요구는 Q-22에서 정한다. 현재 전체 디버그 스냅샷을 정상 클라이언트 전송 규약으로 사용하지 않는다.
- 저장·계정 성장·필드 편집 UI는 해당 요구사항을 정한 뒤 별도 책임으로 추가한다.
- 캐릭터/장비 수치·외형은 데이터 에셋, 새 효과의 실제 판정은 Domain과 표시 소비 지점에서 확장한다.
- 구조 수정 시 현재 소스 경로·연결도·명세 적용 표를 갱신하고 해당 실행 증거를 Verification.md에 남긴다.

### 5.1. 로컬 봇의 연결 구조

현재 1차 봇은 일반 C# 판단 자료/계산과 세션 연결로 구성한다. 행동 규칙·점수의 기준은 [명세 4.14](DevelopmentPlan.md#414-로컬-봇)와 [5.8](DevelopmentPlan.md#58-로컬-봇-행동-평가식과-초기-조정값), 구현 상태·남은 작업은 [Development.md 5.1](Development.md#51-로컬-봇-1차-개발-계획)을 따른다.

| 위치 / 타입 | 한 문장으로 설명한 책임 |
|---|---|
| Domain/Bots/BattleBotObservation | 정상 팀 View에서 자기 상태와 공개 적 대상·기억을 독립 복사한다. |
| Domain/Bots/BattleBotTarget | 현재 관측 가능한 공격 대상의 공개 위치·HP·분류·고정 정보를 보관한다. |
| Domain/Bots/BattleBotCandidate·BattleBotCandidates | 유효 행동/경로·관측 목표·탐색 효과를 가진 유한 후보를 만든다. |
| Domain/Bots/BattleBotScore·BattleBotScoring | 관측 잔여 HP·이미 고른 공격/탐색을 반영해 후보의 점수 항목을 계산한다. |
| Domain/Bots/BattleBotPlanner | 팀 AP 안에서 최고 점수 행동을 반복 선택하고 나머지 캐릭터를 대기로 정한다. |
| Domain/Bots/BattleBotDecision·BattleBotPlan | 독립 관측·버전/규칙 식별자·시드·선택 행동/점수·예약 결과를 기록한다. |
| Application/BattleBotController | 한 경기/팀의 배치·턴별 한 번 계획·기존 Queue/Ready 연결을 진행한다. |
| BattleSession·BattleEvents·LocalBattleSetupView | 모드 설정·조작 권한·자동 배치/준비 진입·재시작·설정 버튼 수명을 연결한다. |
| Editor/Playtest/LocalBotDiagnostics | 마지막 계획을 JSON으로 내보내고 기록 관측/시드로 명령·점수 재현을 검사한다. |

각 주요 타입은 같은 이름의 파일 하나에 둔다. 판단기는 Unity·MatchState·실제 경기 객체·프레임 시간을 받지 않으며 관측과 규칙 사본을 소비한다. 컨트롤러만 LocalBattleMatch를 참조한다. 공통 모드 enum·봇 버전은 GameDefinitions, 봇 점수 가중치는 BattleBotScoring에서 관리한다. 구현 하나뿐인 인터페이스·전역 싱글톤·새 이벤트 버스·팩토리는 추가하지 않았다.

후보·점수·동률 규칙을 변경할 때 BotVersion을 갱신하고 관련 회귀를 실행한다. 현재 버전은 `local-bot-2`이며 공격 중심의 지형 차단 제거와 피해 범위 차단 분리를 반영한다. 게임 수치의 변경은 명세/콘텐츠와 함께 갱신하며 진단에는 규칙 사본과 RulesSignature가 남는다.

#### 5.1.1. 관측·후보·예약 연결

1. BattleSession.Update에서 Match.Tick이 준비 진입을 알리면 컨트롤러의 Prepare를 호출한다. 경기마다 새 컨트롤러를 만들고 턴 번호로 중복 실행을 막는다. 사람의 예약으로 증가하는 Revision은 재계획 조건이 아니다.
2. Capture는 Match.View(봇 팀, now, false)를 사용한다. BattleSession.View의 화면 Player/RevealAll·재생 중간 표시·DebugSnapshot을 사용하지 않는다. 적의 전체 BattleUnit을 복사하지 않고 공개 필드만 BattleBotTarget·정리된 관측 기억으로 옮긴다.
3. 후보의 경로와 목표 거리는 BattlePathfinding.Paths/Distances를 사용한다. 기존 FindPath/Reachable과 같은 탐색 루프·방향 순서를 공유하며 차단 타일은 관측한 기지로 구성한다. 캐릭터 점유·미관측 기지를 몰래 차단하지 않는다.
4. 판단기는 새 상태를 시뮬레이션하지 않고 현재 관측의 잔여 HP·고정·탐색 집계와 남은 AP만 갱신한다. 후보를 캐릭터/행동/좌표순으로 정렬하고 봇 전용 난수로 동률을 선택한다. GetHashCode·컬렉션 열거 순서·프레임 시간을 시드로 쓰지 않는다.
5. 컨트롤러는 현재 턴·now를 전달해 Queue로 예약하고 결과를 기록한다. 미지정/거절은 기존 무료 대기 규칙을 따르며 타일을 바꿔 탐지용 재시도를 하지 않는다. Ready는 토글이므로 완료하지 않은 팀에 한 번만 호출한다.

자료는 준비 진입에만 만들며 HUD 갱신·매 프레임 입력·사람 예약 변경마다 후보를 만들지 않는다. BattleBotPlan은 JsonUtility로 직렬화 가능한 관측/규칙·좌표 목록을 보관한다. 저장된 버전·규칙 식별자와 재실행한 명령/점수가 다르면 진단에서 실패를 보고한다. 현재 경기 상태를 재생하거나 변경하는 기능과 구분한다.

#### 5.1.2. 배치·모드·경기 수명

LocalBattleMatch.AutoDeploy(player, now, out error)는 한 팀의 남은 고정 배치 좌표를 먼저 검사한 뒤 기존 Place로 제출한다. 기존 양 팀 빠른 배치는 유지한다. 봇 대전은 P1 수동 배치 완료 후 P2 컨트롤러를 진행하고, 빠른 배치 도구는 P1과 P2를 각 유효 경로로 완료한다.

DefaultMode는 BattleConfiguration의 실행 기본값이며 설정 화면에서 모드를 바꿀 수 있다. 경기 중 모드 변경, 봇 팀 필드/덱 편집·시점 전환은 세션 진입점에서 거절하고 버튼도 비활성화한다. 전장 선택·명령·제작·완료는 계속 기존 플레이어/코어 검증을 따른다. 정상 HUD는 봇의 예약·점수를 렌더링하지 않는다.

재생 중 판단/예약하지 않으며 정상 턴 경계에서 다시 계획한다. 재시작은 선택 모드를 유지하고 새 경기·새 컨트롤러를 만들어 계획·실행 횟수·진단 상태를 초기화한다. 컨트롤러는 비동기 요청이나 전역 구독을 갖지 않는다. 씬 종료 시 세션 참조를 정리한다. 프리팹의 기존 오브젝트 ID·스크립트 GUID는 유지하고 모드 버튼과 직렬화 참조만 추가했다.


LocalBattleVisualAuthoring은 기존 세션 프리팹의 ID를 보존하면서 HP 바·사망 표식·Grid·범위 윤곽·팔레트를 갱신한다. LocalFieldMapBuilder.UpdateGeometry는 기존 논리 칸을 FieldDefinition에 맞는 Tilemap으로 옮기고 확대 시 새 칸을 채운다. LocalCharacterModelAuthoring은 모델 GUID를 유지하면서 원본 Mount 소켓에 메카를 조립하고 세션의 실제 모델·Renderer 참조를 갱신한다. MechMaterialAuthoring은 원본 UV별 프로젝트 머티리얼, MechAnimationAuthoring은 복사한 클립과 공통 상태 컨트롤러를 생성한다. 기본 씬 재생성도 같은 캐릭터/HP 바와 사망 표식 저작 경로를 사용한다. 자세한 편집 절차는 MechAssets.md를 따른다.

LocalBattleReadabilityAuthoring은 전장 가독성 재질·접지 그림자·장치 신호·공유 보조광을 생성하고 기존 저작 흐름 뒤에 연결한다. 전경 재질은 별도 경로에 복제해 외곽 장식과 분리한다. LocalTileView는 바닥/지형 시야색을, LocalActorView와 LocalWorldMarkerView는 공개된 관측 상태에 따른 림·발광·접지 그림자를 갱신한다. 셰이더는 재질 표현만 계산하고 경기 상태를 조회하지 않는다. 접지 Quad는 별도 충돌체나 Update 없이 상위 오브젝트를 따라가며, 비공개 모델은 기존 활성화 판정을 따른다.

LocalBattleRenderingAuthoring은 같은 갱신 흐름에서 품질 프로필·전투 카메라의 SMAA·Volume·공유 방향광과 전투 씬 환경을 저작한다. BattleVolumeProfile과 BattleStudioReflection은 프로젝트 소유 에셋이며 런타임에 숨은 월드를 반사 캡처하지 않는다. CyberpunkCityAuthoring.RefreshMaterials는 맵 재조립 없이 기존 프로젝트 재질에 원본 ARM/노멀 맵을 연결한다. ReadableObject는 패킹 채널과 SSAO를 처리하고, LocalTileView의 관측 단계별 _Readability 값으로 시야 밖의 광택·금속 반사·발광을 낮춘다. 이 저작 경로는 경기 규칙이나 입력 수명에 새 책임을 추가하지 않는다.


RelayFoundryAuthoring은 Synty 기반 추가 FieldDefinition·600개 GameObject Brush 타일·전용 팔레트와 한국어/영어 이름을 저작한다. RelayFoundryModels는 기지·아이템·관측기·방향 패드와 공유 재질을 만들고 정적 메시를 재질별로 병합한다. RelayFoundryBackdrop은 연속된 서비스 기반과 외곽 설비 배치를 담당한다. 프로젝트 소유의 생성 메시만 갱신하며 외부 원본과 경기 판정을 수정하지 않는다. LocalFieldMapAuthoring은 해당 필드의 편집 요청을 전용 팔레트로 연결하고, Cyberpunk와 Foundry의 로비 버튼 갱신은 LocalSceneAuthoring.UpdateLobbyFields를 공유한다.

## 전투·UI 오디오

BattleAudioLibrary/BattleSoundDefinition은 클립·볼륨·간격·그룹을 보관한다. LocalSoundPlayer는 씬 소유의 10개 2D AudioSource 풀, 동시 상한과 변형 순환·간격·시스템 안내 중 월드 음량 보정을 담당한다. BattleAudio는 공개 BattleView의 상태 전환과 CueRequested/ImpactRequested를 소리로 연결하며 숨은 MatchState의 엔티티를 읽지 않는다. BattleSession.CurrentMessage는 기존 LocalMessage 객체의 키를 표현 계층에 읽기 전용으로 제공한다. LocalUiSoundButton은 Button.onClick을 같은 씬 플레이어에 전달하고, 의미 있는 UI 소리가 나온 프레임의 일반 클릭은 생략한다. 재시작·빠른 재생·시점 변경에 풀을 비우며 비활성화/씬 종료에서 구독을 해제한다. 라이브러리 생성·프리팹 연결은 LocalBattleAudioAuthoring, 원본에서 짧은 사본 생성과 출처 기록은 Tools/Audio/prepare_sfx.py와 SfxManifest.json이 담당한다. [선택과 관리](Audio.md).

## Localization

LocalLocalizationView는 씬의 Localization 초기화·테이블 로딩·언어 버튼·선택 저장·화면 재표시를 관리한다. 앱 기본 Locale은 ko이며 저장된 ko/en 선택을 복원한다. 패키지 초기화와 테이블 프리로드가 완료되기 전에는 HUD CanvasGroup의 표시/입력을 잠근다. Locale 이벤트와 코루틴은 씬 종료 시 정리한다.

GameText는 UI·Content·Messages의 로드된 StringTable을 조회한다. 캐시는 앱 수명에 속하고 SubsystemRegistration에서 초기화한다. 매 프레임 비동기 로딩이나 대기를 하지 않는다. 정적 라벨은 Unity LocalizeStringEvent, 상황별 라벨은 기존 Render와 LocalActionDescription을 사용한다. LocalContentText는 기존 캐릭터/장비 ID와 전장의 LocalizationKey를 표시 키로 연결한다. LocalMessage는 키·인자를 보관해 과거 로그도 현재 언어로 표시하며 코어의 진단 문자열은 LocalErrorText에서 표시 키로 변환한다. Domain은 Localization 패키지를 참조하지 않는다.

LocalLocalizationAuthoring은 공식 CSV Import/Export와 프리팹 연결을 담당한다. 기존 스크립트가 갱신하는 TMP_Text에는 정적 라벨 이벤트를 겹쳐 붙이지 않는다. 제목·주요 수치는 Bold, 버튼은 Medium, 본문은 Regular로 저작하며 BattleConfiguration.DamageNumberFont는 런타임 피해 숫자에 Bold를 전달한다. 원본 SO 수치·이름/ID와 전투 판정·관측 필터는 유지한다. 시야 밖 공격 큐는 ActorId 0을 익명 문구로 처리한다. [결과물과 관리 절차](Localization.md).

## 시야 경계 이동과 공격 예고

ResolutionStep.VisibleCues는 경계를 건너는 인접 Move 큐에 BoundaryDirection만 추가한다. 숨은 Source/Target 좌표를 공개 타일로 치환하는 기존 필터와 이동 이력의 공개 끝점 제한은 유지한다. LocalActorsView는 방향으로 공개 타일의 경계를 계산하고 LocalActorView는 같은 스텝 시간 안에서 공개된 반 구간만 걷기/디더 페이드로 재생한다. ReadableObject 셰이더의 Visibility는 모델·깊이·그림자 패스에 적용한다. LocalActorHealthView는 함께 사라지는 UI의 투명도를 담당하며 진입 모델은 스텝 확정 전 숨은 HP를 읽지 않는다.

BattlePlayback은 ActionPreviewRequested → 기존 ActionLeadSeconds → CueRequested → 기존 비행 시간 → ApplyCue/ImpactRequested 순서로 알린다. LocalBattleEffectsView는 예고에서 중심만 생성하고 LocalActionFeedback은 ImpactRequested에서 기존 전체 기하 범위로 확장한다. 이 이벤트는 자동 카메라 추적과 분리되어 수동 카메라에서도 동일하게 동작한다. 기존 LocalParticleEffect 수명과 시야 마스크를 재사용하며 빠른 재생·초기화·시점 전환·씬 종료의 정리 경로를 유지한다.

## 연속 이동 재생

BattleMovementSegment는 전투 판정과 분리된 표현 전용 값으로 시작 시각·스텝 시간·경로 시작/연속 여부·공개된 다음 방향을 보관한다. BattlePlayback은 필터를 거친 인접 Move 큐끼리만 연결하고 BattleSession을 통해 현재 스텝 정보를 제공한다. 적의 회전 힌트는 현재 스텝 시작 시야에서도 보이는 다음 타일에 한해 만들며 숨은 경로와 포털/교환을 연결하지 않는다.

LocalActorView는 공통 시계로 위치를 보간하고 스텝 확정 Render에서 연속 걷기를 유지한다. 출발·최종 도착의 최대 0.08초 구간만 속도를 부드럽게 바꾸며 중간 스텝은 등속이다. LocalActorAnimation은 처음/마지막에만 걷기·대기를 약 0.08초 블렌딩하고 다음 스텝에서는 걷기 루프를 다시 시작하지 않는다. 공개된 코너 전반부의 방향 예고와 각속도 보간으로 몸체를 약 0.2초에 걸쳐 회전시킨다. 위치 경로는 타일 중심을 따르며 루트 모션을 사용하지 않는다. 숨겨짐·빠른 재생·경로 종료·재시작/씬 종료는 연속 메타데이터와 코루틴을 정리한다.

## 전장 표시 디자인

R-UI-43 / DEC-176. LocalFieldIndicatorStyle은 의미 색과 문양 속성, FieldIndicator.shader는 UV 기반 점선·사선·괄호·조준 문양·레일/화살표를 담당한다. LocalTileHighlightsView가 기존 규칙에서 표시 정보를 구하고 LocalTileView가 공유 평면/재질에 기본 문양과 선택·예약·대상 플래그를 전달한다. 플래그는 기본 범위 문양을 덮어 지우지 않는다. DEC-186에 따라 직접 경로 지정 중의 표시용 targetCell은 PathPreview의 마지막 타일을 사용한다. 최대 거리를 넘어선 커서나 경로를 되돌리는 입력에도 십자를 경로 끝점과 일치시키고, 일반/은신 이동·행동 버튼 없는 직접 드래그에 같은 표시를 쓴다. HoverCell과 명령 경로·거리 검증은 변경하지 않는다. 전장 색은 LocalUiPalette의 SF HUD 색을 재사용한다.

LocalPathView와 LocalMovementHistoryView는 기존 LineRenderer와 풀/리비전 갱신을 유지하며 단위 폭 곡선과 거리당 반복 UV로 트랙을 그린다. DEC-177에 따라 재생 중에는 경로를 숨기고 기록의 메시도 만들지 않으며, 종료 후 선택한 캐릭터의 연속 관측 스텝만 단일 트랙으로 합친다. 부분 관측·포털·불연속 좌표는 끊고 끝점 마름모를 둔다. 이전 기록은 옅은 회청/회적색·불투명도 0.5, 새 지정/확정은 더 넓은 청록/앰버다. 초기 배치의 HoverCell에는 조준 플래그를 켜지 않는다. LocalActorView의 Selection은 같은 평면/재질의 괄호 프레임이다. LocalActionFeedback은 중심/전체 기하 범위 메시의 UV와 중심 플래그를 만들고 공통 재질 사본으로 예고·착탄·페이드를 재생한다. per-cell 중심 UV는 공격 재질에서만 활성화해 일반 타일/LineRenderer의 미지정 UV 채널과 구분한다. LocalParticleEffect는 마스크를 적용할 때 기존 MaterialPropertyBlock 문양 속성을 보존한다.

BattleConfiguration.FieldIndicators는 재질 참조만 보관하고 경기 상태는 보관하지 않는다. LocalFieldIndicatorAuthoring은 원본 타일을 먼저 갱신하고 상속된 동일 표시 속성의 중복 오버라이드를 제거한다. 맵 배치·충돌체·외부 에셋은 변경하지 않는다. 공격 재질/메시는 기존 OnDestroy, 임시 표시/마스크는 기존 효과 수명, 실제 경로 풀은 세션 씬 수명으로 정리한다. [디자인과 관리 경로](FieldIndicators.md).

DEC-181 UI 경계/체력/예약 보완: 로비·인게임은 uGUI/TMP 프리팹을 한 번 생성하고 각 View가 이벤트로 텍스트·색·HP 비율·표시 상태를 갱신한다. LocalHudLayout은 화면 크기/안전 영역, 월드 오버레이는 LateUpdate의 카메라 추적을 담당한다. LocalHealthBarTicks는 동일 간격의 고정 눈금 mesh만 그린다. LocalHealthBarView가 현재 HP와 이번 페이즈의 잃은 HP를 별도 Image 범위로 갱신한다. BattlePlayback의 PhaseHealthLost는 공개 필터를 지난 큐에서 과잉 피해를 실제 HP로 제한해 누적하며 페이즈 결과 확인/Reset/완료에 비운다. 전투 판정에는 사용하지 않는다. LocalOrderMarkersView는 기존 발밑 명령 외에 목표 번호·행동 배지와 동일 타일 배치도 갱신한다. LocalTileHighlightsView는 선택한 확정 예약의 영역을 표시한다.

<a id="ui-layers"></a>

DEC-182: LocalMechUiAuthoring은 로비와 전투의 uGUI 프리팹에 [공용 이미지와 조합 프리팹](../Tools/Art/Sources/HudFrames/AssetSource.json)을 적용한다. 프로젝트 경로의 기준은 `Assets/ProjectFiles`다.

| 경로 | 관리 대상 |
|---|---|
| `Art/UI/Frames` | 같은 윤곽의 내부 배경(Surface)과 테두리(Frame) |
| `Art/UI/Decorations` | CornerBrackets, TopRightCrest, DiagonalHatches, RoundBadge |
| `Art/UI/Atlases` | [HudFrames 아틀라스](../TurnZero/Assets/ProjectFiles/Art/UI/Atlases/HudFrames.spriteatlasv2) |
| `Art/UI/FieldPreviews`, `Portraits`, `Icons` | 전장 미리보기, 초상화, 아이콘 |
| `Prefabs/UI/Frames` | FourCornerCutLayers, BottomRightCutLayers, DiagonalCutLayers |
| `Prefabs/UI/Panels` | TurnTimerLayers, CharacterDetailLayers |
| `Prefabs/UI/Buttons` | ReadyButtonLayers |
| `Prefabs/UI/Indicators` | ApPip |

조합 프리팹은 Surface와 Frame을 같은 경계에 맞추고 장식이 있으면 Decoration을 겹친다. 타이머와 상세 패널은 장식만 패널 밖으로 돌출된다. 버튼의 입력은 원래 오브젝트가 받고 색상 전환은 내부 Surface에 적용한다. READY는 LocalReadyButtonView에서 빗금 색을 갱신한다. 로스터와 행동 버튼은 상태별 색상 갱신에 쓰는 기존 Image에 공용 BottomRightCut 스프라이트를 직접 연결한다.

런타임에는 기존 Image/TMP가 스프라이트와 공개 수치를 표시한다. LocalCharacterPortraitAuthoring은 기존 메카 모델의 색·알파를 보존한 RGBA 초상화를 촬영한다. LocalApPanel은 25개의 정식 AP 아이콘을 최대 두 줄의 GridLayoutGroup으로 배치하고 화면 크기에 맞춰 셀을 갱신한다. LocalHealthBarTicks의 틈은 불투명하며 칸 폭의 40%/로컬 최대 4를 사용한다. LocalUiPalette.Status/Timing은 설명 본문의 의미색이며 공통 스펙 수치·아이콘은 Text 색을 사용한다.

DEC-183·187: LocalRosterCard/LocalBaseStatusView는 연속 바를 사용하고 LocalHealthBarTicks를 비활성화한다. 전장/상세의 고정 눈금은 활성화하며 공통 LocalHealthBarView가 HP/피해 Image를 갱신한다. 피해 해제는 Image를 숨기고 폭을 0으로 바꾸며 남은 HP와 프레임은 유지한다.

DEC-184: AP는 두 줄 대신 한 줄·5개 그룹이다. LocalApPanel.RefreshPipLayout이 기존 GridLayoutGroup 자동 배치를 끈 채 셀 크기/위치를 직접 정해 매 5개 뒤 간격을 넓히며 저작/런타임이 같은 배치 함수를 사용한다. LocalCompactHudAuthoring.ApGaugeSprite는 원본 AP의 알파 경계+2px rect를 ApGauge.asset에 저장한다. 이 Sprite는 원본 텍스처를 참조하므로 원본 PNG와 아이콘 시트의 256×256 규격은 바뀌지 않는다.

DEC-187 구현 위치: LocalCompactHudAuthoring.HealthBar가 배경 아래의 기존 HP Image와 Phase damage fill Image, 고정 눈금, LocalHealthBarView 참조를 연결한다. LocalPlaytestBuilder.AttachHealthBar와 로스터/기지/선택 저작이 같은 경로를 사용한다. HP/피해는 Graphic mesh를 직접 생성하지 않는다. 실제 판정/공개 필터와 PhaseHealthLost의 페이즈 수명은 BattlePlayback에 남긴다.
