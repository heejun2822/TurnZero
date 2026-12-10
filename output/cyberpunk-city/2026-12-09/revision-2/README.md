# 포탈 방향·지휘 기지·보급 상자 — 2026-12-09

Cyberpunk Depot의 후속 디자인이다. 포탈 IN/OUT의 뒤집힌 꺾쇠 방향을 수정하고, 원형 기지를 큰 사각 지휘 기지로, 재료 셀 묶음을 금속 보급 상자로 교체했다. 기존 세 맵·연결형 도시 장애물·램프형 관측기와 전투 규칙은 보존한다.

![장치 디자인](device-design.png)

포탈 두 패널은 실제 프리팹을 위에서 촬영했다. IN의 네 꺾쇠는 중심으로, OUT은 바깥으로 향한다. 기지와 상자는 전면을 확인할 수 있는 고정 조명 미리보기다.

![실제 게임 적용](game.png)

| 대상 | 변경 |
|---|---|
| 포탈 | 막대 회전 부호를 수정해 꼭짓점 방향을 바로잡았다. 기존 낮은 패드와 수평 작동 VFX 유지 |
| 기지 | 사각 기반 2.95×2.95, 높이 3.125의 장갑 본체와 상부 지휘 타워, 네 방향 보조 설비·팀색 신호. 포탈의 SM_Magnet_A를 사용하지 않는다 |
| 아이템 | 폭 1.5·깊이 1.05·높이 약 1.07의 금속 보급 상자. 곡면 뚜껑·보강대·모서리 기둥·손잡이·금색 잠금장치 |
| 기지 HP | 모델 교체 시 윗면 + 0.35와 저작 높이를 비교해 배치. 원래 맵으로 돌아오면 다시 계산 |

모델은 HIVEMIND CyberpunkCity의 SM_Roof_Square_Cap, SM_Block_Rest_03, SM_Vent_Square_C, SM_DumpsterCap, SM_Building_Column_C, SM_Building_Sup_E 등을 조합했다. 금속 부품에는 M_Steel_03을 적용했다. 팀색/표식은 기존 게임의 단순 메시·Device signal 재질을 사용한다. 새 충돌체나 동적 광원은 추가하지 않았다.

[수정 전 방향 오류 재현](portal-direction-before.json)에서 기존 IN 프리팹의 꼭짓점이 바깥으로 향해 실패했다. 수정 후에는 [콘텐츠 EditMode 7/7](content-check.json), [모델·HP 높이·원래 맵 복원 PlayMode 1/1](transition-check.json)을 통과했다. 방향 검사는 각 꺾쇠를 이루는 두 막대의 끝점에서 실제 꼭짓점과 꼬리를 찾고, 포탈 중심까지의 거리를 비교한다. [실제 실행 확인](runtime-check.json)에서 600타일·LayoutError 없음·잘못된 유닛 배치 없음, 기지 윗면 3.125·HP 문구 3.475를 확인했다. 콘솔 오류도 없었다.

`game.png`는 실제 Game View이며 공개 뷰 사본에 검토용 배치를 일시 적용하고 모델과 기존 작동 VFX를 함께 촬영했다. 경기 상태와 원본 씬에는 저장하지 않았다. `device-design.png`는 같은 프리팹을 고정 조명·LOD0으로 촬영해 라벨만 합성한 이미지다. 포탈 패널만 수직 시점이다. AI 생성 시안이 아니다.

재현: `Tools/Checks/CyberpunkRevisionPreview.cs`, `CyberpunkRevisionComparisonPreview.cs`, 이 폴더의 `Compose.ps1`. 프리팹 재생성 메뉴는 **TurnZero > Local Playtest > Create Cyberpunk comparison field**이며 로비에서 **CYBERPUNK DEPOT**를 선택한다.

교체 전 프리팹·저작 코드·게임 화면은 `before/`, 원본 캡처는 `capture-source/`에 보존했다. 검토 후 미저장 씬 변경이 없음을 확인하고 LocalLobby 비변경·Play mode 종료·컴파일 오류 없음으로 복원했다. 전체 테스트 묶음과 모바일 실기기 성능은 이번 변경에서 다시 검사하지 않았다.
