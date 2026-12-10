# 연결형 도시 장애물·램프형 관측기 — 2026-12-09

로비의 **CYBERPUNK DEPOT**에 적용한 실제 Unity 모델과 게임 화면이다. 기존 Courtyard·Moss garden·Slate keep는 보존한다. 이전 Cyberpunk 모델은 `before/`에 복사했으며 [이전 게임 화면](../cyberpunk.png)도 남아 있다.

![게임 화면](game.png)

![모델 확대](design-details.png)

- 높은 장애물: CyberpunkCity 외벽·기둥·지붕 벽·바닥 부품으로 조합했다. 인접한 벽 타일의 내부 외벽을 생략하고 지붕과 받침이 이어진다.
- 낮은 장애물: 콘크리트 차단벽과 보강대다. 약 0.84 높이로, 시야를 막는 약 2.28 높이의 건물과 구분한다.
- 관측기: SM_Lamp_Low의 원통형 본체, 바닥 받침, 팀색 센서 렌즈다. 설치 중에는 팀색 렌즈가 없고 완성 후 기존 스캔 효과를 따른다. 확대 이미지는 모델 상태만 보여주며 파티클은 포함하지 않는다.
- 관측 틴트는 각 재질의 기본색을 보존한다. 창문은 밝은 콘크리트와 구분되는 낮은 청회색이다.

벽 40개·낮은 장애물 24개의 위치와 이동·시야 판정은 이전과 같다. 연결 조합 9종을 저작 시 계산하고 기존 painted 타일 경로로 복제한다. 각 장애물 타일은 원래 바닥 선택 충돌체 하나만 가지며, 모델에는 충돌체를 추가하지 않았다. 나머지 536개 셀은 논리 지형 자료만 저장한다. 기지·포털·아이템·외곽 배경과 캐릭터/VFX는 앞선 비교 맵 구성을 유지한다.

`game.png`는 실제 Game View와 HUD다. 검토용 공개 뷰 사본에 유닛·기지·설치물·아이템을 일시 배치해 촬영했으며 모든 유닛 배치는 이동 가능한 타일이다. `overview.png`는 설정 사본의 줌 제한만 넓혀 전체 배치를 확인한 화면이다. 제품의 카메라 제한과 경기 상태에는 저장하지 않는다. `design-details.png`는 같은 프리팹을 일정한 조명과 LOD0으로 촬영해 라벨만 합성했다. AI 생성 이미지가 아니다.

재현: `Tools/Checks/CyberpunkUrbanComparisonPreview.cs`, `CyberpunkUrbanAssemblyPreview.cs`, 이 폴더의 `Compose.ps1`. 모델 재생성은 **TurnZero > Local Playtest > Create Cyberpunk comparison field**다.

검사: [콘텐츠·연결·재질 5/5](content-check.json), [기존 콘텐츠 6/6](original-content-tests.json), [맵 전환·복원 1/1](transition-check.json), [지형·관측·범위 표시 1/1](terrain-playmode-check.json). 실제 전장 타일 600개·벽 40개와 LayoutError 없음, 새 콘솔 오류 없음도 확인했다. 전체 테스트 묶음과 모바일 실기기 성능은 이번 디자인 변경에서 다시 측정하지 않았다.

모델/재질 원본은 수정하지 않았으며 미저장 검토 씬은 `capture-source/`의 별도 사본으로 보존했다. 종료 후 LocalLobby 비변경·Play mode 종료 상태로 복원했다.
