# 월드 소품과 전장 외곽 에셋

아이템·설치물·기지의 표시 모델과 전장 밖 장식을 Synty Polygon Sci-Fi City 및 Mech Constructor Spiders로 구성했다. 논리 타일·이동/공격/시야 차단·장비 수치·설치/획득 규칙은 그대로다.

## 적용 모델과 출처

| 용도 | 원본 프리팹 | 프로젝트 프리팹 |
|---|---|---|
| 제작 재료 보급 상자 | Synty `Props/SM_Prop_Crate_Military_01` | `Prefabs/World/Craftmaterial.prefab` |
| 포탈 입구·출구 | Synty `Props/SM_Prop_Pillar_03`, `Props/SM_Prop_ControlPanel_02` + Mech Spiders `Top_Weapon_Platform` | `Prefabs/World/PortalEntrance.prefab`, `PortalExit.prefab` |
| 시야 관측기 | Synty `Props/SM_Prop_Antenna` + Mech Spiders `Backpack_Lt_Motor` | `Prefabs/World/VisionBeacon.prefab` |
| 기지 지휘 코어 | Synty `Buildings/SM_Bld_Power_03`, `Props/SM_Prop_ControlPanel_02` + Mech Spiders `Backpack_Med_Frame`, `Antenna_Short` | `Art/Models/Base.prefab` |
| 일반 투사체 | Mech Spiders `Projectile_Bullet` | `Prefabs/World/Projectile.prefab` |

Synty 원본 루트는 `Assets/External/Synty/PolygonSciFiCity/Prefabs`, Mech 원본 루트는 `Assets/External/Mech_Constructor_Spiders/Prefabs`다. 프로젝트 경로는 `Assets/ProjectFiles` 기준이다. 기지 HUD의 `Art/UI/Icons/base.png`도 새 지휘 코어에서 흰색 실루엣으로 촬영했다.

포탈의 광학 필드·입출구 화살표·가동등은 보조 표시용 지오메트리다. 입구는 아래 방향, 출구는 위 방향 화살표를 사용하며 IN/OUT 문자도 유지한다. 기존 피격/불 지대의 원형 범위 표식은 효과 범위를 알리는 용도로 유지한다.

## 전장 외곽

| 맵 | 추가 소품과 원본 |
|---|---|
| Courtyard — 정비 격납고 | Mech `Tanks/Chassis_Carrier_Lvl1` 정비 차체, Synty `SM_Prop_Crate_Large_01`, `SM_Prop_Crate_Military_03` 화물 묶음 |
| Moss Garden — 발전 구역 | Synty `SM_Bld_Power_02`, `SM_Bld_Power_04` 발전 설비와 `SM_Prop_Pipes_03` 배관 |
| Slate Keep — 검문소 | Synty `SM_Prop_Barrier_03`, `SM_Prop_Crate_Military_03`, `SM_Prop_Antenna` 검문·통신 장비 |
| 공통 | `SM_Prop_ControlPanel_02`로 기존 중립 경계의 임시 단말을 교체하고, 전후면에 낮은 보급 상자를 배치. `Environments/SM_Env_Ground_Tile_Floating_Platform_01` 받침과 `Environments/SM_Env_Floor_01` 바닥 패널로 측면 도킹 구역과 전후면 적재 공간을 구성 |

기존 외곽 프리팹의 `Asset perimeter dressing` 자식 아래에 추가했다. 새 장식은 20×30 논리 필드 밖에 있으며 충돌체를 제거했다. 앞쪽 장식은 낮게, 높은 설비는 측면과 뒤쪽으로 배치해 플레이 타일을 가리지 않도록 했다. 기존 데크·난간·맵별 안내색은 유지한다.

## 상태와 입력

- 아이템은 기존 최초/동시 접촉 판정에 따라 사라진다. 모델에 별도 획득 판정을 두지 않는다.
- 포탈 광학 필드는 완료되고 실제 가동 가능한 상태에서만 켠다. 시야 관측기는 `Operational`을 따른다.
- 자기 설치물은 자기 공개 상태를 사용한다. 시야 밖 상대 설치물·아이템은 관측 뷰의 마지막 값으로 표시하고 어둡게 처리하며 활성 광학 효과를 끈다.
- 기지는 기존 BoxCollider들의 위치·회전·크기를 복사해 클릭 영역을 유지했다. 소품과 외곽 장식에는 새 클릭/물리 충돌체를 넣지 않았다.

## 편집·재생성

**TurnZero → Local Playtest → Update world props and field dressing** 메뉴로 갱신한다. 생성 프리팹과 외곽의 생성 자식은 덮어쓰므로 수동 변형을 보존하려면 별도 경로에 복제하거나 조립 코드를 함께 수정한다.

- `LocalWorldPropAuthoring`: 소품·기지·HUD 아이콘 생성과 세션 연결.
- `LocalFieldDressingAuthoring`: 세 맵의 외곽 배치.
- `WorldAssetAuthoring`: 원본 파츠 배치·크기·프로젝트 URP 머티리얼·충돌체 정리.
- `LocalWorldMarkerView`: 원래 표면 재질을 보존하며 상태등·시야·라벨을 표시.

원본 에셋은 덮어쓰지 않는다. Synty의 아틀라스는 유지해 `Art/Materials/WorldProps`에 URP 재질을 만들고 Mech의 중립 재질은 `Art/Materials/Mechs`에서 공유한다.

## 전장 가독성

**TurnZero → Local Playtest → Apply battlefield readability**로 바닥 재질, 전경 재질, 접지 그림자와 신호부, 세션 보조광을 갱신한다. 메카·월드 소품 갱신과 전체 씬 재생성에도 연결되어 있다. 외부 에셋과 전투 데이터는 변경하지 않는다.

- 바닥은 `Art/Shaders/BattlefieldFloor.shader`와 기존 Battlefield 재질을 사용한다. 패널 아틀라스의 대비 0.55·채도 0.6을 적용하며 시야별 밝기는 `LocalTileView`에서 정한다. 데크를 2.94 폭으로 표시해 3 단위 Grid의 검은 틈을 줄인다. 콜라이더·논리 좌표는 그대로다.
- 메카·기지·아이템·장치의 전경용 재질은 `Art/Materials/Readability`에 분리한다. `ReadableObject.shader`는 URP PBR 조명과 기존 알베도·노멀·금속/거칠기·가림·발광 맵을 사용하고, 시선과 표면 법선으로 계산한 약한 림을 더한다. 전경 재질이 외곽 장식의 재질을 덮어쓰지 않는다.
- 세션의 `Object Fill Light`는 강도 0.55의 공유 방향광이며 추가 그림자는 만들지 않는다. 오브젝트마다 개별 광원을 만들지 않는다.
- `GroundShadow.shader`는 발밑 Quad 한 장에 부드러운 원형 감쇠를 그린다. Unlit 바닥에서도 보이며 충돌체·입력·실시간 그림자 계산이 없다. 캐릭터 이동과 함께 따라가며 선택·행동 표시와 독립적이다.
- 보급 상자에는 짧은 황금색 위치 핀, 포탈에는 상단 가동등, 관측기에는 센서 표시, 기지에는 코어 표시를 더한다. 새 장치 표시도 기존 `Ready effect`와 팀/아이템 색을 따른다.
- 잔상과 미관측 상대 장치는 `_Readability`를 0으로 두어 재질 림·발광을 끄고 접지 그림자도 숨긴다. 미가동 장치에는 가동등을 표시하지 않는다. 현재·과거·미탐색 시야 구분과 기존 선택·행동 강조는 유지한다.

단계별 구현 방법과 같은 구도의 비교 이미지는 [가독성 작업 보고서](../output/world-readability/2026-11-28/README.md)에 둔다.

전체 전장 재생성에서도 생성된 `Projectile.prefab`을 그대로 참조하며 기본 구체 투사체로 덮어쓰지 않는다.
