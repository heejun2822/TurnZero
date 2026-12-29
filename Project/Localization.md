# 한국어·영어 UI와 폰트

2026-12-10. Unity Localization 1.5.14를 사용한다. 첫 실행의 언어는 한국어(ko)이며 영어(en)를 함께 제공한다. 로비 오른쪽 위 또는 인게임 설정 창 아래의 언어 버튼으로 변경한다. 선택은 PlayerPrefs의 `TurnZero.Language`에 저장해 씬 전환·다음 실행에 이어간다. 지원하지 않는 저장값은 한국어로 돌아간다.

## 결과물 위치

| 경로 | 역할 |
|---|---|
| `TurnZero/Assets/ProjectFiles/Localization/LocalizationSettings.asset` | 한국어 시작 Locale과 Localization 설정 |
| `TurnZero/Assets/ProjectFiles/Localization/Locales/ko.asset`, `en.asset` | 한국어·영어 Locale |
| `TurnZero/Assets/ProjectFiles/Localization/Tables` | UI·Content·Messages 컬렉션, 공유 키, 언어별 문자열 테이블 |
| `TurnZero/Assets/ProjectFiles/Localization/CSV/UI.csv` | 버튼·HUD·도움말·문장형 행동 설명·툴팁 |
| `TurnZero/Assets/ProjectFiles/Localization/CSV/Content.csv` | 캐릭터·스킬·장비·전장 이름과 장비 설명 |
| `TurnZero/Assets/ProjectFiles/Localization/CSV/Messages.csv` | 준비·배치·예약·오류·시뮬레이션·결과 안내 |
| `TurnZero/Assets/ProjectFiles/Localization/Addressables` | 로케일·테이블 로딩과 빌드용 Addressables 설정 |
| `TurnZero/Assets/AddressableAssetsData/DefaultObject.asset` | Unity의 기본 Addressables 설정 연결 |
| `TurnZero/Assets/ProjectFiles/Art/Fonts` | Pretendard Regular·Medium·Bold Dynamic SDF |
| `TurnZero/Assets/External/Fonts/Pretendard` | 원본 OTF, SIL Open Font License, 출처 |

현재 키는 UI 151개, Content 24개, Messages 80개로 총 255개이며 언어별 문자열 테이블은 6개다.

게임은 Tables의 Unity 문자열 테이블을 읽는다. CSV는 같은 데이터를 편집·교환하는 용도다. 두 곳을 서로 다르게 수정한 채 두지 않는다.

## 번역 수정

1. Unity의 Localization Tables 창에서 UI·Content·Messages를 편집하거나 CSV의 `Korean(ko)`·`English(en)` 열을 수정한다.
2. CSV를 수정했다면 **TurnZero → Localization → Import CSV and apply UI**를 실행한다. 테이블 가져오기, Smart String 설정, 테이블 프리로드, 프리팹 폰트/정적 라벨 연결을 함께 갱신한다. Play 모드에서는 실행하지 않는다.
3. Unity에서 테이블을 수정했다면 **TurnZero → Localization → Export string tables to CSV**로 CSV에 반영한다. 가져오기 메뉴도 마지막에 현재 테이블을 CSV로 내보낸다.
4. 기존 `Key`와 `Id`는 유지한다. 새 항목은 읽을 수 있는 고유 키를 추가하고, 새 행의 Id는 비워 Unity가 생성하게 한다. Excel 등에서는 큰 정수 Id가 반올림되지 않도록 Id 열을 텍스트로 가져온다. 쉼표·줄바꿈·따옴표는 CSV 규칙으로 감싼다.

숫자가 포함된 문장은 Smart String으로 관리한다. 예를 들어 `ui.cooldown`은 한국어 `재사용 대기 중 · {0}턴에 사용 가능`, 영어 `On cooldown · Ready on turn {0}`이며 코드가 실제 재사용 턴을 전달한다. 거리·범위·피해·지속 시간도 기존 게임 데이터에서 읽는다. `{0}` 같은 인자 번호와 `<link>`, `<color>`, `<sprite>`, `<nobr>` 등의 TMP 태그는 번역 시 보존한다. 영어 타일·턴 수에는 복수형 서식을 사용한다.

새 캐릭터·장비는 기존 콘텐츠 ID로 이름 키를 추가한다. 전장 에셋에는 표시용 `LocalizationKey`가 있다. 전투 규칙 데이터의 Name·Id·enum을 번역된 문자열로 바꾸지 않는다. 새로운 코어 진단 오류를 UI로 노출할 때는 LocalErrorText의 키 변환과 Messages 테이블을 함께 추가한다.

## 표시와 수명

월드의 마지막 관측 상태바는 `ui.last_seen`에 관측 경과 턴 수 한 개를 전달한다. 한국어는 `{0}턴 전`, 영어는 `{0}T AGO`를 사용한다. 이름·HP를 함께 전달하던 이전 3인자 형식은 사용하지 않는다. 번호 배지·시간 아이콘과 함께 표시하며 현재 HP바와 구분한다.

- 제목·턴·주요 수치는 Bold, 버튼·일반 HUD는 Medium, 설명·도움말·툴팁·안내/로그 본문은 Regular를 사용한다. TMP의 가짜 볼드 대신 실제 굵기 에셋을 연결한다.
- 정적 라벨은 LocalizeStringEvent, 상황별 라벨은 GameText와 기존 Render 경로를 사용한다. LocalMessage는 키와 인자를 보관해 현재 안내와 과거 전투 로그도 언어 변경에 맞춰 다시 표시한다.
- LocalLocalizationView는 초기화와 테이블 로딩을 기다린 뒤 화면을 연다. 언어 전환 중 입력을 잠그고 완료 후 로비·HUD·관측 가능한 월드 표시를 갱신한다. 코루틴과 Locale 이벤트 구독은 씬 오브젝트가 정리한다.
- 세 테이블은 프리로드하며 매 프레임 번역 파일을 읽지 않는다. 기존 타이머 캐시에는 Locale을 포함한다. GameText의 테이블 캐시는 앱 수명에 속하며 Play 초기화 시 비운다.
- 폰트의 Dynamic·멀티 아틀라스와 원본/라이선스 배포 조건은 [폰트 안내](../TurnZero/Assets/ProjectFiles/Art/Fonts/README.md)를 따른다. 출시 전 실기기에서 글리프 최초 생성 시간과 메모리를 측정한다.


## 실행 파일 빌드

Localization 테이블과 Locale은 Addressables로 로드한다. 실행 파일을 만들 때 Addressables 콘텐츠 빌드도 함께 수행해야 한다. Addressables Groups 창의 Build → New Build → Default Build Script를 실행하거나 플레이어 빌드에 Addressables 빌드를 포함한다. Editor Play 모드의 Asset Database 로딩만 확인한 결과를 실제 실행 파일 검증으로 간주하지 않는다.

2026-12-10 콘텐츠 빌드와 한국어·영어 실제 화면 검토를 완료했다. 실행 파일 전체 빌드·실기기 성능은 별도 확인 대상이다. [화면과 검사 기록](../output/localization/2026-12-10/README.md).
