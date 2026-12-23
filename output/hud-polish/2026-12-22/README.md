# HUD 경계·페이즈 체력 변화·예약 목표 식별

DEC-181 / TC-181~183. 실제 Unity uGUI 화면이다. 전체 캡처는 합성하거나 새 디자인으로 그리지 않았다.

| 화면 | 확인 내용 |
|---|---|
| [기본 선택 화면](battle-selected-ko.png) | 상세 상단 중복선 제거, 양측/상세 초상 2px 사각 경계, 안쪽 단축키, 위아래가 유사한 인벤토리 간격, 거리 청록/범위 앰버/피해 적색. 같은 목표에 #1 공격·#3 스킬 배지. 선택 예약의 효과 범위 강조 |
| [세로 900×1600](battle-portrait-ko.png) | 같은 테두리·키 여백·인벤토리·목표 배지와 안전 영역 |
| [넓은 부활 버튼](revive-ko.png) | 버튼 표면은 테두리에서 2px, Q는 좌상단 7px/5px. 가로 폭이 커져도 여백이 늘어나지 않음 |
| [실제 피해 적용 프레임](phase-damage-ko.png) | 3페이즈 공격으로 아군 #1·#2·#4에 각 3 피해. HP 숫자는 현재 값, 전장/로스터/상세 바는 이번 페이즈의 잃은 3칸을 앰버로 유지. 실제 피해 숫자는 백색 #F5F7FA·짙은 외곽선 |
| [페이즈 종료 후](phase-cleared-ko.png) | #1 11/14, #2 4/7, #4 6/9를 유지하며 앰버 손실 칸만 비움 |

기본 선택 화면은 실제 로비 Quick deploy와 명령 입력으로 만들었다. 부활 촬영은 Play 모드의 공개 뷰에서 HP 0/AP 25를 지정한 UI 검사 상태다. 피해 촬영은 런타임 설정 사본에서 적 #1을 사거리 안으로 옮긴 후 실제 공격 예약과 BattleSession.Resolve/판정/재생을 사용했다. 피해 사진은 ImpactRequested 시점에 ScreenCapture를 요청해 정상 1.6초 실행·0.9초 결과 확인의 실제 프레임을 얻었다. 진단 위치/시간/HP/AP는 프로젝트 데이터·씬에 저장하지 않았다. 상대의 첫 미관측 최대 HP와 시야 밖 감광은 유지한다.

## 구현

- LocalCompactHudAuthoring/LocalMechUiAuthoring과 LocalBattleSession.prefab을 갱신했다. PortraitBorder.png는 64×64 POT nine-slice(경계 2px)이며 Git LFS가 적용된다. 기존 아이콘 원본은 유지한다.
- LocalHealthBarTicks는 모든 구분선을 같은 폭으로 그리고 양 끝에 반 간격을 둔다. 각 바 안의 HP 칸 폭과 간격이 동일하다. HP 수에 따른 서로 다른 바의 총 길이는 기존과 같다.
- BattlePlayback은 공개 필터를 지난 큐의 실제 HP 손실을 누적한다. 과잉 피해는 남은 HP로 제한하고 결과 확인 후·완료·Reset에 비운다. 새 판정이나 프레임 의존 게임 규칙은 추가하지 않는다.
- LocalOrderMarkersView는 아군 목표에 번호·정식 아이콘을 표시한다. 같은 타일은 번호 순으로 쌓고 선택 배지는 앰버 테두리·1.15배 크기로 구분한다. 포털 양 끝도 포함하며 대기/시점/재생에 따라 갱신한다. LocalTileHighlightsView는 선택된 공격/스킬 예약의 벽을 고려한 실제 효과 범위를 표시한다. 포털/교환은 대상 타일, 관측기는 관측 범위를 사용한다.
- UI는 uGUI/TMP 프리팹을 인스턴스화하고 이벤트로 수치·색·표시 상태를 갱신한다. 화면 크기는 LocalHudLayout, 월드 오버레이의 카메라 추적은 LateUpdate, HP 눈금은 Graphic mesh가 담당한다. 전체 HUD를 OnGUI로 매 프레임 새로 만들지 않는다.

## 검증

| 검사 | 결과 |
|---|---|
| [컴파일](compile.json) | 오류 0, 기존 파티클 에디터의 사용 중단 API 경고 5 |
| [전체 EditMode](editmode.json) | 175/175 |
| [재생 PlayMode](playback-tests.json) | 14/14. 누적/과잉/숨은 피해·페이즈 종료/Reset 포함 |
| [전장 표현 PlayMode](presentation-tests.json) | 최종 19/19. 동일 HP 간격·정확한 앰버 칸 수, 넓은 부활 inset, 같은 타일 목표·대기·시점 전환 포함 |
| [인게임 조작 PlayMode](smoke-tests.json) | 30/30 |

검사는 중복 합산하지 않는다. 첫 EditMode 검사에서 월드 오버레이 재저작 뒤 Slot number 폰트가 기본값으로 돌아간 것을 발견해 프리팹 폰트/현지화를 다시 연결한 후 전체 175개를 통과했다. 런타임 폰트 캐시와 CSV 내보내기 바이트는 작업 시작 사본으로 복원했다. 원래 LocalLobby 비변경·영어·Play 정지·RunInBackground false로 복귀했다. 전체 PlayMode, 모바일 실기기와 플레이어 빌드는 미검증이다. 커밋/푸시하지 않았다.
