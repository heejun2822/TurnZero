# 문장형 행동 설명

2026-12-10 / DEC-168 / R-UI-15·18 / TC-155

행동 상세를 공통 AP·행동 페이즈·쿨다운 1행과 문장형 효과 설명으로 변경했다. 아래 화면은 실제 LocalBattle Game View이며 아이콘이나 글자를 촬영 후 덧붙이지 않았다.

![고정·지속 피해·포털 설명의 실제 게임 화면](examples.png)

원본 Game View: [고정 스킬](binding.png) · [불 지대](cinder.png) · [포털](portal.png) · [세로 화면](portrait.png). 비교 이미지는 같은 크기의 실제 화면 영역을 자르고 나란히 배치한 것이다. [최종 포털 표시 값](portal-inspection.json).

- 거리·범위: 청록 / 피해: 붉은색 / 지속·시점: 금색 / 상태: 보라색 / HP: 녹색.
- 이동·공격·스킬 5종·장비 3종·부활·제작·대기를 각각 설명한다. 범위 0은 단일 타일, 교환은 거리 제한 없는 아군 대상으로 표시한다.
- 수치는 실제 ActionSpec·CharacterSpec·EquipmentSpec·GameRules·상태 정의에서 읽는다. 부활 AP는 현재 턴 기준 비용이다.
- 본문 키워드 전체에 마우스 호버/터치 토글 툴팁을 제공한다. 설명이 바뀌거나 비활성화되면 닫는다. 현재 쿨다운·이동 불가·AP 부족은 하단 상태 줄로 구분한다.
- 본문은 18 크기를 유지한다. 긴 설명은 휠/드래그로 스크롤하며 메인 AP/인벤토리/준비 버튼의 위치는 고정한다.
- 인라인 아이콘은 기존 256×256 PNG 16개를 그대로 묶은 1024×1024 TMP 아틀라스다. 버튼·로스터 원본과 픽셀 단위 동일성 검사를 통과했다.

## 검사

| 검사 | 결과 |
|---|---|
| 전체 EditMode | [157/157](editmode.json) |
| 관련 PlayMode | [29/29](hud-playmode.json) |
| 최종 단복수 문구 | [5/5](description-final.json) |
| 최종 레이아웃·좁은 설명 영역 | [1/1](layout-final.json) |
| 최종 프리팹·아이콘 자산 | [4/4](hud-asset-final.json) |

첫 툴팁 검사는 TMP의 spriteCount 집계값이 0으로 남아 실패했다. 실제 문자는 Sprite 타입으로 렌더링되고 있었으며, 테스트를 실제 characterInfo의 elementType 기준으로 수정한 뒤 관련 29개가 모두 통과했다. [초기 결과](tooltip-playmode.json). 최종 여백은 기본 5줄 설명이 불필요한 스크롤바 없이 들어오게 조정했다. 이후 문구 5개와 레이아웃 검사를 다시 실행했다.

모바일은 에디터 해상도와 합성 터치 이벤트로 확인하며 실기기·실행 파일 빌드는 이번 범위에 포함하지 않았다. 경기 밸런스나 판정은 변경하지 않았다.

## 구현과 재현

- [LocalActionDescription](../../../TurnZero/Assets/ProjectFiles/Scripts/Presentation/UI/LocalActionDescription.cs): 정의 기반 문장·강조·용어 설명.
- [LocalActionDetailsView](../../../TurnZero/Assets/ProjectFiles/Scripts/Presentation/UI/LocalActionDetailsView.cs): 공통 수치·공개 정보·사용 상태 연결.
- [LocalActionTextTooltip](../../../TurnZero/Assets/ProjectFiles/Scripts/Presentation/UI/LocalActionTextTooltip.cs): TMP 링크 호버/터치·수명·스크롤 초기화.
- [LocalInlineIconAuthoring](../../../TurnZero/Assets/ProjectFiles/Editor/Playtest/LocalInlineIconAuthoring.cs): 동일 원본 아이콘의 TMP 아틀라스 생성.
- [LocalCompactHudAuthoring](../../../TurnZero/Assets/ProjectFiles/Editor/Playtest/LocalCompactHudAuthoring.cs): 기존 HUD 프리팹 재배치와 연결. Unity 메뉴 `TurnZero > Local Playtest > Apply compact in-game UI`로 재적용한다.
- [실행 확인 스크립트](../../../Tools/Checks/ActionDescriptionInspection.cs): 선택한 행동의 문구/원본/글자 크기/내용·뷰포트 높이/실제 Sprite 문자 수를 기록한다.

검토용 경기만 TurnIncome 25·재료 10·긴 준비 시간으로 복제해 모든 행동을 쉽게 열었다. 원본 설정 에셋에 저장하지 않았다. [변경 전 프리팹](LocalBattleSession.before.prefab.txt)을 보존했다.

마지막 프리팹 비교에서 기존 전체 HUD 재배치 도구가 자동 크기 텍스트의 표시값을 다시 저장한 부분을 확인해, 이번 설명창과 무관한 AP 제목/전장 예약 비용의 글자 크기 설정을 변경 전 값으로 보존했다. LocalLobby 비변경·Play mode 종료·컴파일 오류 없음으로 복원했다. [에디터 상태](final-editor.json), [콘솔](final-console.json). 코드 그래프는 `graphify update .`로 갱신했다(3448 nodes / 7438 edges).
