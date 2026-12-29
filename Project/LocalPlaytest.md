# 로컬 로비·인게임 실행 가이드

| 항목 | 내용 |
|---|---|
| Git 최초 확인 | 2026-10-22, eba3e9b |
| 직전 마지막 커밋 | 2026-10-23, ed5cc8a. 총 5개 커밋, 이후 기획 문답에서 작업 트리 수정 |
| 현재 점검 / 갱신 | 2026-11-18, 20×30 샘플 전장과 로비 공용 선택 반영 |
| 역할 / 관리 조건 | 현재 로컬 씬의 실행·조작·데이터 편집 안내. 실행/입력 변경 시 갱신 |
| 게임 기준 / 현재 차이 | [DevelopmentPlan.md](DevelopmentPlan.md) / [Development.md](Development.md#2-명세와-현재-구현의-차이) |
| 구조 / 검증 | [GameArchitecture.md](GameArchitecture.md) / [Verification.md](Verification.md) |
| 이전 판본 | [재편 전 가이드](Archive/2026-10-28/LocalPlaytest.md) |

한 기기에서 양 팀을 번갈아 조작하거나 사람 P1 대 봇 P2로 플레이하는 로컬 개발 도구다. 아래 조작은 현재 구현 안내이며 최종 입력 기획의 확정과 구분한다. 확정된 로컬 전투 차이 PT-01~14를 반영하고 Unity 자동 검사를 실행했다. 전체 수용 플레이와 실기기 검증은 계속 필요하다. 실행 증거는 Verification.md 5장에서 확인한다.

봇은 1차 범위의 이동·기본 공격·스킬·대기·부활을 판단하며 제작·장비 행동은 사용하지 않는다. 사람은 기존 제작·장비를 사용할 수 있다. 규칙·점수는 [개발 명세](DevelopmentPlan.md#414-로컬-봇), 구현/검증 상태는 [개발 현황](Development.md#51-로컬-봇-1차-개발-계획)을 따른다.

## 1. 실행

1. Unity 6000.3.5f2에서 TurnZero 프로젝트를 연다.
2. 메뉴 **TurnZero > Local Playtest > Open game** 또는 [LocalLobby.unity](../TurnZero/Assets/ProjectFiles/Scenes/LocalLobby.unity)를 연다. 현재 빌드 설정의 첫 씬이다.
3. Play를 누르고 **BATTLEFIELD**에서 **COURTYARD**, **MOSS GARDEN**, **SLATE KEEP** 중 하나를 고른다. 두 팀은 같은 전장을 쓴다. 오른쪽 아래 **LOCAL TWO PLAYER**를 눌러 **HUMAN VS BOT**으로 바꿀 수 있다. 봇 대전에서는 P2 장비 덱을 기본값으로 고정한다. 장비 UI는 5칸에서 빈칸과 정의된 3종을 순환하며 중복을 건너뛴다. 양측 각각 1종 이상 선택해야 배치를 시작할 수 있다.
4. **START MATCH**를 누르면 별도 [LocalBattle.unity](../TurnZero/Assets/ProjectFiles/Scenes/LocalBattle.unity)로 이동해 P1 기지 → P1 캐릭터 5명을 배치한다. 봇 대전에서는 이후 P2가 자동 배치되고, 로컬 2인에서는 P2 기지 → P2 캐릭터 5명을 직접 배치한다. 캐릭터는 벽에 가리지 않는 자기 기지 시야 안에 둔다. 로비의 **QUICK DEPLOY**는 양 팀을 자동 배치한다.
5. 턴 안내 후 준비 중 행동을 예약한다. 봇은 준비 진입에 한 번 판단·완료하며 사람이 READY하면 바로 판정/재생한다. 로컬 2인에서는 **TAB / VIEW P2**로 상대도 조작하고 양측 완료 또는 시간 만료에 판정/재생한다.
6. 경기 중 **LOBBY**, 종료 후 **BACK TO LOBBY**로 로비에 돌아간다. 같은 실행 동안 필드·덱·모드 선택은 유지된다. 전환 중 버튼은 잠기고 로비 로딩 완료 후 필드·자기 덱·모드·시작 버튼을 다시 사용할 수 있다. 봇 상대 덱은 계속 편집할 수 없다. 다시 시작하면 새 경기·봇 판단 상태로 시작한다. 앱 종료 후 설정 영구 저장은 지원하지 않는다.

LocalBattle 씬만 직접 Play하면 기본 모드·필드·덱으로 수동 배치부터 시작한다. 설정 변경과 정상 전체 흐름 검증은 LocalLobby에서 시작한다.

실행 도구 근거: [LocalPlaytestBuilder.cs](../TurnZero/Assets/ProjectFiles/Editor/Playtest/LocalPlaytestBuilder.cs), 입력 근거: [BattleInput.cs](../TurnZero/Assets/ProjectFiles/Scripts/Input/BattleInput.cs)와 [BattleSession.cs](../TurnZero/Assets/ProjectFiles/Scripts/Application/BattleSession.cs).

## 2. 현재 조작

| 목적 | PC | 터치 / 화면 버튼 |
|---|---|---|
| 아군 선택 | 모델·카드 클릭, 1~5 | 모델·카드 탭 |
| 적 상세 확인 | 현재 모델·마지막 관측 실루엣·적 카드 클릭 | 같은 모델·실루엣·카드 탭 |
| 중첩 타일 선택 | 행동 미선택 상태에서 바닥 반복 클릭, 또는 개별 카드 | 바닥 반복 탭·카드 |
| 캐릭터 중심 | 카드 더블클릭, 같은 숫자 키 빠르게 2회 | 카드 더블탭 |
| 이동 | Q 후 타일 클릭, 선택 캐릭터 왼쪽 드래그 경로 | 이동 버튼 후 타일, 선택 캐릭터 드래그 |
| 공격 / 스킬 | W / E 후 대상 타일 | 해당 행동 버튼 후 대상 |
| 장비 / 제작 | R: 미장착은 제작 선택, 장착은 사용 목표 지정 | R 버튼. 제작 재료 슬롯으로 제작/교체 선택 |
| 대기 / 예약 교체 | T | WAIT. 예약을 대기로 교체하고 예약 AP 해제 |
| 지정 취소 / 선택 해제 | Esc 또는 전장 우클릭 | 지정 중이면 목표/드래그 경로/포털 단계만 취소하고 선택 유지, 비지정이면 선택 해제. 확정 예약·AP 유지 |
| 선택 해제 | 상세 X 또는 비지정 상태의 빈 전장 클릭 | 같은 닫기/빈 타일. 예약 유지 |
| 부활 | 사망 아군 카드 → REVIVE → 부활 타일 | 동일 |
| 카메라 이동 / 줌 | 빈 전장 드래그 / 휠 | 빈 전장 드래그 / 핀치 |
| 재생 카메라 자동 복귀 | C 또는 AUTO CAMERA | 수동 전환 후 우측 하단 AUTO CAMERA |
| 준비 완료 / 해제 | Enter | READY / UNREADY |
| 시점 전환 | Tab, 로컬 2인에서만 | VIEW P1 / P2. 봇 대전은 VS BOT 표시·전환 비활성 |
| 타이머 정지 | P | PAUSE / RESUME |
| 강제 판정 / 재생 넘기기 | Space | RESOLVE / FAST |
| 조작 안내 / 개발 도구 | F1 | 메인 창 톱니. 도움말 아래 시점·일시정지·강제 판정·시야·로비 복귀 |

- 중첩 모델은 같은 타일 안에서 분산 표시한다. 논리 위치는 같은 타일이며 모델 직접 클릭과 바닥 순환 선택을 구분한다.
- 행동 지정 중에는 모델·실루엣·바닥 클릭으로 타일을 겨냥한다. 실루엣이 가리키는 타일은 적의 마지막 관측 위치다. 행동 지정 전 실루엣을 고르면 마지막 관측값과 이전 턴에 보였던 이동 경로를 확인할 수 있다.
- 공격형 행동을 선택하면 지형과 관계없는 맨해튼 사거리의 지정 가능 타일을 청록 점선/모서리 문양으로 표시한다. 벽 타일과 벽 너머도 중심으로 지정할 수 있다. 유효 목표에 커서를 놓으면 앰버 사선으로 중심에서 벽에 막히는 실제 피해 범위를 보여주고 중심에는 조준 문양을 둔다. 낮은 장애물은 이동만 막으며, 벽은 이동·시야·피해 범위 확산을 막는다. 발사 경로가 벽에 가려져도 예약 중심에 도달하며 위치 변경 후 사거리를 다시 검사하지 않는다.
- AP가 부족한 행동 버튼은 비활성화되고 비용이 빨갛게 표시된다. 단축키·드래그로도 목표/경로 지정을 시작할 수 없다. 기존 예약을 교체할 때는 선택 캐릭터의 예약 AP를 돌려받아 계산하며 예약 자체는 실패로 취소되지 않는다.
- 경로 드래그는 이동력까지 미리보기를 제한한다. 십자 지점 표시는 현재 경로 끝점에 맞추며 한도를 넘겨 움직여도 마지막 타일에 남는다. 지나온 타일로 되돌리면 경로와 십자가 함께 줄어든 끝점으로 이동한다. 일반 이동과 은신 이동에 같은 규칙을 적용한다. 한도 밖에서 버튼을 놓으면 현재 경로 끝점으로 예약한다. 유효하지 않은 최종 경로 제출의 처리는 명세 기준 재검증 대상이다.
- UI 위 드래그/휠은 전장 카메라 입력과 구분한다. 시뮬레이션 중 전장을 드래그하거나 줌하면 수동 카메라로 전환된다. 재생 중 명령 편집은 잠긴다.
- 준비 완료 후 상대가 아직 완료하지 않았다면 READY 버튼으로 해제할 수 있다. 예약·AP·남은 시간은 유지한다. 양측 완료나 마감 후에는 편집할 수 없다.
- 같은 페이즈 이동은 한 구도에서 한 칸씩 함께 재생하고 공격/교환은 자기 팀 번호순 → 상대 팀 번호순으로 재생한다. 수동 상태로 재생을 마치면 마지막 위치·줌으로 다음 준비를 시작한다.
- 현재 행동 중인 공개 캐릭터는 발밑의 앰버 맥동 괄호 프레임으로 강조한다. 동시 이동은 해당 스텝의 캐릭터들을 함께 표시하며 다음 행동·완료·재시작 때 일반 선택 표시로 돌아간다. 숨은 적이나 지속 지대의 시전자에게는 표시하지 않고 빠른 재생에서는 생략한다.
- 시뮬레이션 동안에는 경로를 숨기며 종료 후 준비 단계에서 선택한 캐릭터의 이전 경로만 옅은 회청색(적은 회적색)으로 표시한다. 연속 구간의 코너는 하나로 잇고 적의 미관측 구간·포털은 연결하지 않는다. 새 지정 청록/확정 앰버 경로와 구분되며 기록은 새 시뮬레이션 시작 시 비운다.
- 처치 AP는 턴 마무리의 실제 증가량으로 강조한다. 아이템은 최초/동시 접촉 확정 시 바로 제거하며 회색의 미관측 기억은 재관측 때 갱신한다.
- **VISION / DEBUG**, 빠른 배치·강제 판정·타이머 정지는 테스트 도구다. 정상 시야와 온라인 정보 공개를 검증할 때 디버그 모드를 끈다.
- 타이머 정지는 준비 시간만 멈춘다. 준비 완료와 강제 판정은 계속 사용할 수 있다.
- 1~5·Q/W/E/R/T·Enter는 DEC-147, Esc/전장 우클릭은 DEC-185를 따른다. 우클릭은 초기 배치나 빠른 이동을 실행하지 않으며 UI 위/시뮬레이션 중에는 전장 취소를 하지 않는다. 드래그 취소 뒤 버튼을 놓아도 경로를 예약하지 않는다. 미정 제스처 충돌·최소 터치 크기·재바인딩·실기기 수용은 Q-18에서 계속 관리한다.

오른쪽 아래 메인 창은 선택 유무와 관계없이 같은 위치/크기다. 선택 상세/명령은 그 위에 나타나며 선택 해제 시 숨긴다. 사용 가능·예약은 각 AP 숫자 오른쪽에 표시한다. 상대와 아군 로스터는 가로 화면의 왼쪽 위·아래에, 좁은 화면의 상단 타이머 아래와 하단 중앙에 배치한다. 양측 번호와 팀색 하트를 표시하고 아군 예약은 체력바 아래 아이콘과 비용, 대기는 아이콘만 표시한다. 상대 관측 중에는 밝게, 시야 밖에는 초상화와 HP 전체를 어둡게 표시한다. 우상단은 경과 턴, 최초 미관측은 `-`이며 최대 HP를 기본 표시한다.

행동 상세는 제목 아래 AP/페이즈/쿨다운 1행과 문장형 효과 설명이다. 세 스탯은 공통 밝은 색의 아이콘·굵은 수치로 표시하며 개별 프레임 없이 얇은 구분선으로 본문과 나눈다. 거리·범위는 청록, 피해는 붉은색, 지속·시점은 금색, 상태는 보라색으로 강조하며 버튼/로스터와 같은 원본 아이콘을 문장에 사용한다. 수치는 현재 정의에서 가져오고 범위 0은 단일 타일로 표시한다. 아이콘을 포함한 강조 구절에 마우스를 올리거나 터치하면 용어와 처리 규칙을 확인한다. 터치는 다시 눌러 닫으며 설명 변경/선택 해제 때 정리한다. 긴 본문은 휠/드래그로 스크롤하며 AP·인벤토리·준비 버튼은 움직이지 않는다. 현재 쿨다운/사용 불가는 본문 아래 상태 줄로 구분한다. 인벤토리는 2행×4열 8슬롯을 유지하며 투명한 안쪽과 얇은 테두리를 사용한다. 제작 재료와 수량은 첫 슬롯에 표시한다. 제작 재료를 누르면 선택한 아군의 제작/교체 목록이 R 버튼 아래 작은 팝업으로 열린다. 장비 3종을 세로로 선택하며 CLOSE로 닫는다. 화면 전체 암막은 없다.

턴·현재 페이즈·준비 타이머는 화면 상단 중앙에서 확인한다. 왼쪽에는 앞자리 0 없는 큰 턴 숫자, 가운데에는 현재 페이즈와 시점, 오른쪽에는 타이머를 배치하고 얇은 세로 구분선으로 나눈다. 타이머는 준비 시간 10초 이하에서 적색으로 바뀌며 경고음이 한 번 울린다. 마지막 5~1초에는 짧은 비프가 초마다 울린다. 일시정지·자기 팀 준비 완료·시뮬레이션에서는 새 알림이 울리지 않으며 같은 초의 화면 갱신·시점 전환으로 중복하지 않는다. 오른쪽 아래 AP는 같은 크기의 사용 가능/예약 수치와 단일 가로 게이지로 표시한다. 청록은 사용 가능, 앰버는 예약, 회색은 빈 용량이며 한 눈금은 1AP다. AP 상한은 '최대 25'로 한 번만 표시한다. 예약을 대기로 바꾸면 앰버 눈금이 청록으로 돌아오며 실제 AP 소비 시점은 기존 규칙과 같다. 세로 화면에서도 상단 경기 상태와 상대 로스터·명령 창을 분리한다.

기본 UI는 건메탈 패널·챔퍼 모서리·회청색 얇은 외곽선과 컴포넌트별 사다리꼴·빗금 장식·밝은 글자로 표시한다. 준비/시작/로비 복귀의 주요 버튼은 어두운 청록 면과 밝은 글씨를 사용한다. 준비 버튼의 ENTER 키캡은 번역 문구와 분리하며 준비 완료 상태는 양 끝의 앰버색 빗금으로 구분한다. 명령 버튼은 같은 면 위에 단축키·아이콘/이름·비용을 배치하고 별도 검은 배경을 깔지 않는다. 지정/예약은 기존 테두리·아이콘·이름 강조로 구분하며 별도 상단 선은 만들지 않는다. 로스터의 큰 배경은 투명하게 두고 기지와 캐릭터마다 독립된 카드 프레임을 사용한다. 로비 전장 카드는 최대 5열의 두 줄 구성으로 미리보기와 이름을 확보한다. 한글은 어절 단위 줄바꿈을 사용하고 긴 설명은 기존 스크롤로 확인한다. 일반 버튼의 Hover/포커스는 명도 차이로, 지정 중인 행동과 로비의 선택 전장은 백색으로 구분한다. 이미 예약한 행동은 앰버로 표시하며 지정 중인 행동의 테두리·아이콘·이름은 백색으로 맞춘다. 아군·전장 사거리·사용 가능 AP의 청록, 예약의 앰버, 적군·위험의 적색은 유지한다.

## 3. 데이터와 씬 편집

경로는 Unity 프로젝트 TurnZero 기준이다.

| 위치 | 편집 대상 |
|---|---|
| [LocalBattleConfiguration.asset](../TurnZero/Assets/ProjectFiles/Data/LocalBattleConfiguration.asset) | 콘텐츠 참조·HP/시야·AP·부활·재료·시간·재생 속도·카메라·시드·프로필 메모 |
| [Data/Characters](../TurnZero/Assets/ProjectFiles/Data/Characters) | HP·이동/공격/스킬 수치·효과·모델·초상화 |
| [Data/Equipment](../TurnZero/Assets/ProjectFiles/Data/Equipment) | 장비 행동·설치 HP·포털 기간/거리·아이콘 |
| [Data/Fields](../TurnZero/Assets/ProjectFiles/Data/Fields) | 같은 크기를 사용하는 필드 프리셋 |
| [LocalLobby.prefab](../TurnZero/Assets/ProjectFiles/Prefabs/LocalLobby.prefab) | 로비 설정 UI·컨트롤러 연결 |
| [LocalBattleSession.prefab](../TurnZero/Assets/ProjectFiles/Prefabs/LocalBattleSession.prefab) | 세션 연결·월드/HUD 배치 |

수치 변경 후 새 Play 또는 REMATCH로 상태를 다시 초기화한다. SO 데이터는 경기별 일반 C# 상태로 복사한다. 최종 기획 수치를 바꾸는 작업이라면 DevelopmentPlan.md의 해당 콘텐츠/VAL 표도 함께 갱신한다.

낮은 장애물과 벽은 맵마다 별도로 정의한다. 좌표와 에셋 편집법은 아래 필드 저작에 정리한다.

경기 설정의 Initial Zoom은 시작 거리 비율, Zoom Sensitivity는 휠/핀치 감도다. 현재 기본값은 0.28과 2.4이며 Minimum/Maximum Zoom은 0.14/0.28이다. 최대 줌아웃 거리는 최대 줌인 거리의 두 배다. 시뮬레이션 자동 구도도 Maximum Zoom을 상한으로 사용하며 이동 전체가 들어오지 않으면 주요 그룹을 표시한다. 이 값은 구현 설정이며 확정된 전체 게임 밸런스/입력 목표가 아니다.

#### 시뮬레이션 재생 조정

공개할 행동이 있는 페이즈 시작에만 PHASE 0~4처럼 번호를 표시하고, 상단에서 현재 페이즈를 확인할 수 있다. 행동이 없거나 비공개 행동만 있는 페이즈는 안내와 대기 없이 상태만 갱신한다. 턴 마무리도 공개할 AP 보상이 있을 때만 재생한다. 공격/스킬은 대상 추적 → 실행 → 공개 명중·HP 결과 → 다음 행동 순서다. 명중 때만 짧게 카메라가 흔들린다. 이동의 동시 스텝과 기존 공격 순서는 유지한다.

LocalBattleConfiguration의 Move Seconds는 기본 0.45이며 이동 스텝 사이 대기 설정은 제거했다. 걷기는 연속 경로 끝까지 유지하고, 출발/도착의 최대 0.08초와 몸체 코너 회전 약 0.2초를 부드럽게 연결한다. 한 칸 판정·시야·아이템 획득은 각 도착 시 갱신한다. Action Seconds 1.6, Phase Intro Seconds 1.1, Action Lead Seconds 0.5, Result Hold Seconds 0.9로 안내·예고·결과 대기를 조정한다. Hit Shake Seconds 0.25와 Hit Shake Strength 0.18로 흔들림을 조정하며 어느 쪽이든 0이면 반응이 사라진다. 재생 중 SPACE/RESOLVE는 빠른 재생으로 전환한다.

Movement Camera Maximum Distance Ratio의 초기값은 0.72다. 자동 이동 구도가 전체 필드 기준 거리의 72%를 넘겨야 하면 양 팀의 공개 접점과 아군 이동 수를 기준으로 주요 그룹을 고른다.

#### 선택·HP·사망/부활 표시

유효 타일이나 수동 경로로 예약하면 목표 지정이 자동 종료된다. 다음 모델/카드를 클릭하면 캐릭터 선택으로 처리한다. 실패한 목표는 다시 지정할 수 있으며 포털은 입구 다음 유효 출구까지 골라야 완료한다. 은신 이동을 예약한 뒤 새 드래그는 일반 이동으로 시작한다.

행동 버튼의 금색 아이콘·테두리는 확정 예약, 청록색 테두리·글자는 현재 목표 지정 중인 행동이다. 이동 예약 후 공격 버튼을 누르면 이동은 금색으로 남고 공격은 청록색으로 강조된다. 같은 행동을 다시 지정 중이면 금색 아이콘과 청록색 테두리가 함께 표시된다. 지정 완료나 Esc/전장 우클릭 취소 시 지정 강조가 해제된다.

전장의 번호는 HP 바 왼쪽 프레임에 표시하고 HP 바는 2.16×0.3 월드 단위로 직전보다 가로·세로 1.5배 확대했다. HP 1마다 한 칸이며 5 HP 간격은 더 굵은 눈금이다. 예약 행동은 캐릭터 발밑의 작은 배지로 표시한다. 현재 공개 캐릭터의 HP 바 색은 자기 시점의 아군이 청록, 적군이 빨강이다. 5종 메카는 청색 중장갑 이족·보라색 경량 이족·주황색 화염 궤도·녹색 거미 제어·황금색 거미 저격형으로 구분한다. 중첩은 위치만 분산하며 모델 크기를 줄이지 않는다. 초상화는 현재 모델을 촬영한 공용 이미지다. 현재 시야 타일은 밝은 지형색, 탐색했지만 현재 시야가 없는 타일은 짙은 회색, 미탐색 타일은 거의 검정으로 구분한다.

메카 조립 방법과 재생성 메뉴는 [MechAssets.md](MechAssets.md)를 따른다. 다리의 루트 모션은 꺼져 있고 타일 이동에 맞춰 걷기/궤도를 재생한다. 공개 발사에만 무기가 반응하며, 같은 페이즈의 공격을 보장한 뒤 공개 사망에만 짧은 넘어짐을 표시한다. 시야 밖 잔상에는 애니메이션을 재생하지 않는다. 제안용 Kestrel 모델은 기본 편성에 포함되지 않는다.

아이템·포탈·관측기·기지는 SF 보급 상자·입출구 게이트·안테나·지휘 코어로 표시한다. 포탈의 광학 필드는 가동 상태에서만 켜지고 시야 밖 상대 장치는 어둡게 표시한다. 전장 외곽에는 맵별 화물·정비·발전·검문 소품을 배치했다. 사용한 프리팹과 갱신 메뉴는 [WorldAssets.md](WorldAssets.md)에 정리했다.

양측 확정 사망 카드는 초상화·HP를 어둡게 하고 빨간 X를 겹쳐 표시한다. 사망 상세의 행동 영역은 왼쪽의 넓은 부활 버튼과 원래 오른쪽 위치의 T 대기 버튼으로 바뀐다. 대기 버튼 또는 T로 부활 위치 지정과 확정 부활 예약을 취소하고 예약 AP를 해제할 수 있다. 대기는 0 AP이며 부활 불가 상태에서도 자기 정상 준비 중 사용할 수 있다. 적은 두 버튼 모두 비활성이다. 숨은 적의 부활은 재관측 전까지 사망 표시를 유지한다.

### 3.1. 필드 저작

현재 필드는 Local Battle > World > Field / 20 x 30 > Field Grid 아래 **Allied Field / Neutral Field / Enemy Field** Tilemap으로 구성한다. 바닥 크기 2.8×2.8, 간격 3, Grid.cellSize (3, 3, 1)의 XZY 좌표이며 P1 Y=0~11, 중립 Y=12~17, P2 Y=18~29다.

맵을 바꿀 때는 [Data/Fields](../TurnZero/Assets/ProjectFiles/Data/Fields)에서 **Field-01**, **Field-02**, **Field-03** 중 하나를 선택하고 Inspector의 **Edit Terrain Tilemap**을 누른다. 해당 맵의 3D 프리팹과 **FieldPalette**가 열리고 **GameObject Brush**가 선택된다. 씬의 LocalFieldMap Inspector에서도 같은 버튼으로 연결된 맵을 열 수 있다.

추가 전장 **Field-RelayFoundry**도 같은 버튼으로 편집한다. 이 맵은 **Art/RelayFoundry/FoundryPalette**의 Ground tile·Wall tile·Cover tile을 사용하며 Grid 규격과 논리 좌표는 같다. **TurnZero > Local Playtest > Create Relay Foundry field**로 전장·외곽·기지·아이템·설치물과 로비 슬롯을 재생성한다. 생성 에셋의 수동 수정을 유지하려면 별도 복제하거나 저작 코드에 반영한다. 자세한 선택 근거와 모델 구성은 [에셋 선택](AssetSelection.md)에 둔다.

1. 팔레트에는 Courtyard·Moss Garden·Slate Keep 세 묶음이 있다. 각 묶음의 **Ground**, **Neutral Ground**, **Low Obstacle**, **Wall** 중 배치할 3D 프리팹을 고른다.
2. 다른 프리팹으로 바꿀 칸은 먼저 지우고 칠한다. 셀당 프리팹 하나를 유지한다. 지운 칸은 전투에서 일반 바닥으로 판정한다.
3. 논리 X=0~19, Y=0~29, Z=0 범위에서 작업한다. 3D 월드에서는 XZY Grid를 사용하므로 전후 방향이 월드 Z다. P1은 논리 Y=0~11, 중립은 Y=12~17, P2는 Y=18~29다.
4. 프리팹을 저장하고 새 경기를 시작하면 배치된 오브젝트의 **FieldTerrainCell.Kind**와 셀 좌표를 전투 규칙에 반영한다. 자동 배치를 사용하는 맵에서는 기지와 기본 배치 칸의 통로를 확인한다.

실제로 칠하는 타일은 [TerrainTiles 프리팹](../TurnZero/Assets/ProjectFiles/Prefabs/World/TerrainTiles)에서 편집한다. 바닥은 **Deck panel**, 지형 모델은 **Wall** 또는 **Low obstacle** 자식이다. **FieldTerrainCell.Kind**는 전투에서 읽는 지형 종류다. **Surface**는 타일 클릭 충돌체, **Range outline**은 행동 범위 표시다.

경기 화면은 저장한 타일 프리팹을 사용한다. FieldDefinition의 **Ground**·**Alternate**는 맵 색상, **Appearance**는 기본 메시·지형 모델과 외곽 프레임을 지정한다. 지운 칸은 기본 바닥으로 채워 표시한다. 외곽 프레임은 타일 클릭과 판정에 관여하지 않는다.

### 3.2. 재생성 도구

**TurnZero > Local Playtest > Apply mech UI skin**은 기존 로비·인게임 프리팹에 SF 메카 스타일을 재적용한다. 로비의 초상 로스터와 공개 지형 미리보기, 장비 덱, 언어 버튼과 시작 버튼을 배치하며 인게임의 패널·프레임·표시 색을 통일한다. 메인 HUD의 영역과 선택 시에만 보이는 상세, 같은 원본 행동 아이콘·문장 설명·인벤토리·예약 동작을 유지한다. 팔레트는 LocalUiPalette, 시각 저작은 LocalMechUiAuthoring, 스프라이트와 조합 프리팹은 [UI 에셋 구성](GameArchitecture.md#ui-layers)을 따른다. 표준 씬/HUD/기본 맵 저작 경로에도 연결되어 있다.

**TurnZero > Local Playtest > Apply character and field presentation**는 현재 캐릭터/HP 바·사망 표시와 3×3 필드/팔레트를 적용한다. 원본 편집을 보관한 뒤 저작 도구를 사용한다.

로비 첫 번째이자 기본 선택은 **CYBERPUNK DEPOT**다. 순서는 **Cyberpunk Depot → Courtyard → Moss garden → Slate keep → Relay Foundry**이며 기존 세 전장은 그대로 선택할 수 있다. Cyberpunk Depot는 Courtyard와 같은 지형 배치를 HIVEMIND 콘크리트·설비·도시 외곽으로 표현하며 기지·아이템·포털·관측기도 함께 바뀐다. 새 조합 프리팹의 재생성은 **TurnZero > Local Playtest > Create Cyberpunk comparison field**, 기본 순서만 적용하는 메뉴는 **Use Cyberpunk as default field**다. 원본 팩을 직접 편집하지 않으며 사용 모델과 URP 준비 방식은 WorldAssets.md에서 관리한다.

**TurnZero > Local Playtest > Build scene and missing defaults**는 없는 기본 에셋을 만들고 씬·세션 프리팹을 다시 저작한다. 기존 SO 수치는 유지하지만 직접 편집한 씬/프리팹 배치는 재생성 전에 보관한다. 일반 실행에는 Open game을 사용한다.

Local Profile Notes는 v2로 갱신했다. 게임 규칙의 기준은 DevelopmentPlan.md이며 메모와 구현 차이는 Development.md에서 확인한다.


### 3.3. View 컴포넌트 편집

LocalBattleSession.prefab을 열고 수정할 화면 오브젝트를 선택한다. 예를 들어 Match header는 LocalMatchHeaderView, Timer는 LocalTurnTimerView, Selection header는 LocalSelectionView, Equipment crafting은 LocalEquipmentView가 담당한다. 각 컴포넌트의 Inspector에는 해당 표시 요소에 필요한 텍스트·이미지·버튼 참조만 둔다.

- 기존 화면을 수정할 때 해당 오브젝트의 컴포넌트와 참조를 편집한다. 카드·AP·모델·타일 컴포넌트도 같은 방식이다.
- 오브젝트를 교체할 때 새 오브젝트에 해당 View를 추가하고 UI 참조를 연결한 뒤, Game HUD의 LocalBattleHud 또는 World의 LocalBattleWorld에 있는 해당 컴포넌트 슬롯을 바꾼다. 게임을 다시 시작하면 BattleBootstrap이 Bind한다.
- 도움말·결과·교체 확인처럼 처음 꺼져 있는 패널도 루트의 참조를 유지한다. 타이머를 추가할 때 전체 상태를 매 프레임 새로 생성하지 말고 SecondsLeft를 사용한다.
- World 아래 Field / 20 x 30·Characters and bases·Planned path와 Items, structures and effects의 하위 그룹에서 범위·모델·경로·필드 표식·일시 효과를 각각 편집한다.

전체 컴포넌트와 책임은 [GameArchitecture.md](GameArchitecture.md#21-오브젝트별-view-구성)에 정리했다. 씬 재생성 도구도 같은 연결을 생성하지만, 일반 표시 수정에 전체 씬 재생성을 사용할 필요는 없다.

**TurnZero > Local Playtest > Apply compact in-game UI**는 기존 세션 프리팹의 HUD만 갱신한다. LocalHudIcons.asset과 Art/UI/Icons의 Sprite를 공통 사용하며 씬·전장·캐릭터 모델을 다시 만들지 않는다. 개별 PNG는 256×256이며 범위·사거리·공격·스킬에 서로 다른 아이콘을 사용한다.

### 3.4. 봇 판단 진단

- 준비 단계에 진입한 봇 경기에서 메뉴 **TurnZero > Local Playtest > Bot > Export last decision**을 실행한다. 마지막 판단의 정상 관측·규칙 사본·봇/규칙 식별자·시드·행동/대상/경로·점수 항목·예약 결과를 `Tools/Checks/Results/last-bot-plan.json`에 저장한다. 파일은 저장소 루트 기준이며 실행 로그와 같이 Git 제외 대상이다.
- **Replay exported decision**은 저장한 관측·시드로 판단기를 다시 실행해 규칙 식별자·명령·점수의 일치를 검사한다. 현재 경기 상태를 바꾸지 않는다.
- 정상 HUD에는 봇 예약·점수를 표시하지 않는다. VISION/DEBUG는 사람의 디버그 표시만 바꾸고 봇은 항상 P2의 정상 관측으로 판단한다.
- `BattleConfiguration.DefaultMode`로 새 실행의 기본 모드를 정하고 `RandomSeed`로 재현 시드를 정한다. 기본 모드는 로컬 2인이다. 장비 포함 승률·최적 판단을 평가하는 도구로 1차 봇을 사용하지 않는다.

## 4. 테스트와 판정 기준

Unity Test Runner에서 현재 인게임 EditMode·PlayMode 테스트를 실행한다. 에디터 자동화는 테스트 어셈블리의 LocalTestRun.Begin(mode, outputPath)로 같은 검사를 실행하고 XML을 저장할 수 있다. 씬 전환 전 사용자 편집 내용을 저장하거나 버릴지 결정한다.

루트 `global.json`은 `.slnx` 솔루션을 읽을 수 있는 .NET SDK 10.0.401을 선택한다. Unity 게임의 대상 프레임워크는 그대로 유지한다. Unity가 패키지를 가져온 뒤 아래 명령으로 코어 검사를 실행할 수 있다. 검증 도구 자체의 대상은 `net8.0`이므로 .NET 8 런타임도 필요하며, SDK 변경 후 첫 실행에는 필요한 타기팅 팩을 복원한다.

```powershell
dotnet run --project Tools/Checks/TurnZero.Checks.csproj
```

검증 ID·기대 결과·과거 실행 범위와 새 결과는 [Verification.md](Verification.md)에 관리한다. Tools/Checks/Results는 실행 로그·XML·렌더 증거 저장 위치이며 과거 기록의 경로가 현재 체크아웃에 존재하는지는 실행 시 함께 확인한다.

일반 Unity 검사는 관련 테스트 이름 또는 현행 `TurnZero.Tests.EditMode`, `TurnZero.Tests.PlayMode` 어셈블리 필터를 지정한다. Unity 전체 발견 목록에 있는 패키지 예제 검사는 현행 게임 검증에서 제외한다. `Assets/ProjectFiles/Prototype`의 이전 코어·씬·타일맵·PlayMode 검사는 기본 컴파일/발견 대상에서 제외한다. 이전 구현을 확인할 때만 Unity의 해당 빌드 대상 Scripting Define Symbols에 `TURNZERO_PROTOTYPE_TESTS`를 추가하고, 보관 어셈블리 `TurnZero.Tests` 또는 `TurnZero.PlayModeTests`를 지정해 실행한다. 확인 후 심벌을 제거하면 기본 범위로 돌아간다.

현행 어셈블리 전체의 회귀가 필요할 때만 아래처럼 범위를 지정한다. 평소에는 변경된 기능의 클래스·메서드 검사부터 실행한다.

```powershell
unity command test run --mode editor --filter_type assembly --filter TurnZero.Tests.EditMode --async_tests true
unity command test run --mode playmode --filter_type assembly --filter TurnZero.Tests.PlayMode --async_tests true
unity command test status
```

위의 .NET 검사 명령도 현행 규칙만 실행한다. 이전 코어 검사까지 포함하려면 다음 명령을 명시적으로 사용한다.

```powershell
dotnet run --project Tools/Checks/TurnZero.Checks.csproj -p:IncludePrototypeTests=true
```

이전 씬 `Assets/ProjectFiles/Prototype/Scenes/Battle.unity`와 빌드 씬 등록·기본 모델 생성 폴백은 보존한다. [보관 프로토타입 가이드](Archive/2026-10-28/Prototype.md)의 16×24 맵·4인 편성·옛 조작을 현재 LocalBattle 가이드에 섞지 않는다.

모델 수정 후 **TurnZero → Local Playtest → Update character portraits**로 5종 초상화를 다시 촬영할 수 있다. 모델 외형 일괄 저작과 전체 로컬 콘텐츠 생성에도 같은 촬영 경로가 연결되어 있다.

한글용 TMP 폰트는 `Art/Fonts`의 Pretendard Regular·Medium·Bold SDF 에셋을 사용한다. Dynamic·1024×1024·Multi Atlas와 빌드 시 동적 캐시 초기화를 설정했다. TMP_Text의 Font Asset에 연결하며 원본 OTF는 `Assets/External/Fonts/Pretendard`에 유지한다. [설정·사용법·검증](../TurnZero/Assets/ProjectFiles/Art/Fonts/README.md)에 자세히 정리했다. 로비·인게임 UI와 피해 숫자에 역할별 굵기를 연결했으며 생성 도구도 같은 연결을 유지한다. 로비 오른쪽 위 또는 인게임 설정 창에서 한국어/영어를 바꿀 수 있다. 첫 실행은 한국어이며 선택을 저장한다. [테이블·CSV 위치와 편집 방법](Localization.md)을 따른다.

전장 가독성은 **TurnZero → Local Playtest → Apply battlefield readability**로 갱신한다. 바닥 패턴 대비·전경 림·접지 그림자·아이템 위치 표시와 세션 보조광을 함께 적용한다. 전경 재질은 `Art/Materials/Readability`, 셰이더는 `Art/Shaders`에 있으며 기존 메카/월드 소품 갱신과 전체 씬 재생성 후에도 다시 연결된다. [표현과 관측 기준](WorldAssets.md#전장-가독성), [단계별 화면](../output/world-readability/2026-11-28/README.md)

불타는 지대는 생성 시 및 이후 3페이즈의 판정 시점에 지대 안에 있는 적에게만 피해를 준다. 이동 중 통과 피해가 없으며 해당 판정 전에 벗어나면 피할 수 있다. DEC-152에 따라 현행 유지로 검토를 종료했다. [Development.md 5.7](Development.md#57-불타는-지대-검토-결과)을 따른다.

전투 이펙트는 **TurnZero → Local Playtest → Apply Synty battle effects**로 저작한다. `Data/LocalBattleConfiguration.asset`의 `Effects`가 `Data/BattleEffects.asset`을 참조하고, 5종 프로필과 공통 효과는 `Prefabs/Effects`의 게임 프리셋을 사용한다. 전체 씬 재생성에도 연결되어 있어 별도 수동 배선은 필요 없다. 이 메뉴를 다시 실행하면 프리셋의 크기·색·입자 설정은 저작 도구 기본값으로 돌아간다. 원본 Synty 프리팹은 수정하지 않는다. [상황별 실제 사용 목록](WorldAssets.md#synty-전투-이펙트--2026-12-05)

시뮬레이션 중에는 공격 중심의 금색 맥동 예고를 먼저 확인한 뒤 투사체를 따라간다. 비행 중에는 중심 타일만 표시하고 실제 착탄 시 전체 범위로 확장한다. 별도 화살표와 캐릭터 위 행동 문구는 없다. 범위 안내는 실제 중심의 전체 십자/마름모를 필드 경계까지만 표시하며 벽·시야에 잘리지 않는다. 중심 타일은 더 밝고 금색 안내는 착탄 시 주황색으로 바뀐 뒤 결과 확인까지 남는다. 실제 피해는 기존처럼 벽에 제한되므로 준비 중 실제 피해 미리보기와 구분한다. 피격 시 기체 섬광과 `-5` 같은 피해 숫자만 표시한다. 캐릭터 번호는 HP 바 왼쪽 프레임에 있으며 기존 머리 위 HP 수치는 숨긴다. 활성 상태는 HP 바 위에 ROOT·STEALTH로 표시하며, 동시에 적용되면 두 줄로 표시하고 해제되면 숨긴다. 기본 실행은 1.6초, 결과 확인은 0.9초다.

시야 경계를 오가는 적은 공개 타일과 경계 사이를 걷는 애니메이션과 디더 페이드로 연결한다. 숨은 반 스텝·숨은 끝점은 보여주지 않는다. 포털과 위치 교환은 기존 순간이동 방식이다.

전투·UI 효과음은 **TurnZero → Local Playtest → Apply battle and UI sounds**로 연결한다. `Data/BattleAudio.asset`에서 클립·볼륨·간격을 조절한다. 생성 원본은 `Tools/Audio/SfxManifest.json`, 짧은 게임용 WAV 생성은 `Tools/Audio/prepare_sfx.py`이며 두 외부 팩은 보존한다. 같은 시점의 이동은 짧은 대표음 하나로 묶고 빠른 재생에서는 전투 소리를 생략한다. [전체 매핑과 중첩 정책](Audio.md).

전장 표시는 **TurnZero → Local Playtest → Apply field indicator design**으로 일괄 적용한다. 색 기준은 `LocalFieldIndicatorStyle`, 문양은 `FieldIndicator.shader`, 공통 재질은 `BattleConfiguration.FieldIndicators`에서 관리한다. 초기 기지/캐릭터 배치에는 후보 십자만 표시하고 마우스 조준 문양은 숨긴다. 이동 지정은 청록, 확정 이동은 앰버다. 재생 중에는 경로를 숨기고 종료 후 준비 단계에서 선택 캐릭터의 이전 경로만 옅은 회청색(적은 회적색) 트랙으로 표시한다. 코너는 예약 경로처럼 연결하며 미관측 구간·포털은 잇지 않는다. 새로운 표시용 이미지 에셋은 필요하지 않다. [색·문양 표와 프리팹/런타임 생성 위치](FieldIndicators.md).

페이즈 중 잃은 HP 칸은 앰버로 남아 해당 페이즈 결과 확인이 끝나면 사라진다. 체력 수치는 실제 남은 HP를 뜻한다. 예약 목표의 `#번호 + 행동 아이콘`은 해당 로스터 슬롯의 명령이며 같은 타일의 목표는 위로 쌓인다. 캐릭터를 선택하면 해당 목표 배지와 예약 범위를 강조한다. 대기로 바꾸면 그 캐릭터의 배지가 사라지고 포털 예약은 양 끝에 나타난다. 실제 피해 숫자는 밝은 백색이며 짙은 외곽선으로 착탄 범위와 분리한다.

AP 수정 25개는 원본 그림의 투명 여백을 줄인 한 줄로 표시하고 5개마다 간격을 조금 넓힌다. 패널 폭은 유지한다. 청록은 사용 가능, 앰버는 예약, 회색은 빈 용량이며 위 수치와 같은 의미다. 설명문의 상태는 #AD8FE6 보라, 지속 턴·페이즈·쿨다운은 #8FB6FF 파랑이다. 장식선은 큰 조작 창/독립 대화창에만 짧게 들어가고 상태 전용 창과 내부 요소에는 없다.

양측 로스터의 캐릭터·기지 체력바는 작은 크기의 가독성을 위해 칸을 나누지 않는다. 위의 현재/최대 HP 숫자와 이번 페이즈에 잃은 연속 앰버 구간으로 상태를 확인한다. 전장과 캐릭터 상세 바는 눈금을 유지한다.

체력바는 고정 프레임과 별도 HP/앰버 Image를 사용한다. 피해 직후 앰버는 현재 HP 끝부터 페이즈 피해 전 HP까지 표시하며 결과 확인 후 폭 0/숨김으로 정리한다. 로스터는 연속형, 전장·상세는 눈금을 유지한다. **Apply compact in-game UI**가 HUD와 월드 HP 참조를 함께 재저작한다.
