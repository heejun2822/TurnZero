# 기지·포탈·아이템 디자인 — 2026-12-09

이 문서는 첫 장치 교체 버전이다. 후속 [지휘 기지·보급 상자와 포탈 방향 수정](../revision-2/README.md)이 현재 구현이다.

Cyberpunk Depot에 적용한 실제 Unity 프리팹과 게임 화면이다. 기존 세 맵과 앞서 만든 연결형 도시 장애물·램프형 관측기를 보존하고, 기지·포탈 입출구·제작 재료까지 교체했다.

![장치 디자인](device-design.png)

![실제 게임 화면](game.png)

| 대상 | 구성과 구분 |
|---|---|
| 기지 | SM_Magnet_A 원형 기반과 상단 링, SM_Vent_Square_A 보호 프레임, 중앙 팀색 코어·상단 표시. 지름 2.7, 높이 약 1.56 |
| 포탈 입구 | SM_Magnet_A 낮은 패드, 중앙으로 모이는 꺾쇠와 작동 면. 지름 2.4, 높이 약 0.31 |
| 포탈 출구 | 같은 패드, 바깥으로 퍼지는 꺾쇠. 입출구 라벨과 기존 팀색 유지 |
| 제작 재료 | 금속 받침과 SM_Magnet_A 셀 마감, 금색 셀 세 개. 전체 폭 1.05 |
| 관측기 | 앞서 만든 SM_Lamp_Low 기반 센서와 기존 팀색 렌즈·스캔 VFX |

신호·셀은 게임 자체의 단순 메시와 음영을 받는 Device signal 재질이다. 모든 환경 모델/텍스처는 HIVEMIND 원본을 재사용한다. 캐릭터는 Mech Constructor, VFX는 기존 Synty를 유지한다. 새 충돌체나 동적 광원은 추가하지 않았다.

완성된 포탈의 Synty 입구/출구 프리셋을 별도 래퍼에서 90도 눕히고 0.7배로 줄였다. 포탈 면을 HorizontalBillboard로 맞추고 패드 위에서 수직으로 뻗던 전기 트레일은 이 래퍼에서만 숨겼다. FieldAppearance의 두 선택적 VFX 참조를 사용하며 기본 맵·설치 중 효과·관측 마스크·숨김·제거는 기존 경로를 따른다.

검사는 [콘텐츠 6/6](content-final.json), [새 포탈의 설치→완성·반복·관측 마스크·비공개·원본 맵 복원 1/1](portal-final.json), [모델·기지 HP 높이·맵 복원 1/1](transition-final.json), [기존 화염·포탈 상태/완성 중복 방지 1/1](original-effects-check.json)을 통과했다. 실제 전장은 600타일이며 LayoutError 없음, 검토용 유닛 배치의 잘못된 지형 셀 없음과 콘솔 오류 없음도 확인했다.

`game.png`는 실제 Game View다. 공개 뷰 사본에 유닛·기지·장치·아이템을 일시 배치하고 모델 및 작동 효과를 함께 렌더했다. 원본 경기/씬에는 저장하지 않는다. `device-design.png`는 같은 프리팹을 고정 조명과 LOD0으로 촬영해 라벨만 합성한 이미지이며 파티클은 포함하지 않는다.

재현: `Tools/Checks/CyberpunkDevicesComparisonPreview.cs`, `CyberpunkDevicesPreview.cs`, 이 폴더의 `Compose.ps1`. 프리팹 재생성은 **TurnZero > Local Playtest > Create Cyberpunk comparison field**다. 로비에서 **CYBERPUNK DEPOT**를 선택한다.

이전 장치 프리팹·저작 코드·맵 에셋·게임 화면은 `before/`에, 미저장 검토 씬과 원본 캡처는 `capture-source/`에 보존했다. 종료 후 LocalLobby 비변경·Play mode 종료·컴파일 오류 없음 상태로 복원했다. 전체 테스트 묶음과 모바일 실기기 성능은 이번 변경에서 다시 검사하지 않았다.
