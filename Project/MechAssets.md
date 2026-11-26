# Mech Constructor 사용 가이드

현재 캐릭터 5종의 모델·초상화·애니메이션에 사용하는 에셋이다. 전투 규칙과 능력치는 [DevelopmentPlan.md](DevelopmentPlan.md)를 따른다. 추가 캐릭터는 별도 제안이며 기본 편성에 넣지 않는다.

## 1. 원본과 조립 순서

- [LtMed README](../TurnZero/Assets/External/Mech_Constructor_LtMed/Readme_MC_LtMed.txt): 경량·중형 이족 다리, 어깨, 조종석, 배낭, 화염방사기·기관총·포·로켓·레이저, 소형 비행체.
- [Spiders README](../TurnZero/Assets/External/Mech_Constructor_Spiders/Readme_MC_Spiders.txt): 거미·변형·궤도 다리, 차량, 조종석·어깨·배낭, 저격포·전기 무기·유탄발사기.
- [Spiders 통합 FBX 설명](../TurnZero/Assets/External/Mech_Constructor_Spiders/Models/X_Spiders_Big_Scene_Readme.txt): Unity 외 도구에서 사용할 큰 장면의 애니메이션 프레임 구간이다. Unity에서는 이미 분리된 프리팹·클립을 우선 사용한다.

1. `Prefabs`의 다리를 시작점으로 배치한다. 원본 FBX보다 프리팹이 소켓과 리그·컨트롤러를 함께 보기 쉽다.
2. LtMed는 `Legs/HIPS/Pelvis/Top/Mount_top`, Spiders는 `Legs/ROOT/Pelvis/Top/Mount_top` 계열의 소켓을 찾는다. 실제 프리팹에는 `Mount_Top`처럼 대소문자가 다른 이름도 있다.
3. 소켓 아래에 어깨 또는 조종석을 넣고 **로컬 위치 0, 회전 0, 스케일 1**로 맞춘다. 어깨를 먼저 넣었다면 그 안의 `Mount_cockpit`에 조종석을 붙인다.
4. `Mount_Weapon_L/R`, `Mount_Weapon_top`, `Mount_backpack`, 로켓 전용 소켓에 해당 파츠를 붙인다. 소켓 이름과 계층은 파츠마다 다르므로 같은 이름의 첫 항목을 무조건 사용하지 않는다.
5. 전체 캐릭터를 별도 루트로 묶고 전체 루트에서 게임 크기를 조절한다. 다리 뼈나 개별 소켓 스케일은 변경하지 않는다.

무기의 `Barrel_end`, `Barrel_end_번호`는 총구 위치다. 총알·레이저·화염 이펙트의 생성 기준으로 사용할 수 있다. 좌우 파츠를 음수 스케일로 뒤집으면 리그·노멀·총구 방향 문제가 생길 수 있어 기존 좌우 소켓과 올바른 회전을 우선한다.

### 다른 차체

- 빈 다리 상단은 LtMed `Models/Legs_top_cap.fbx`, Spiders `Models/Legs_Mount_Top_Caps.fbx`의 캡으로 막을 수 있다.
- 비행체와 버기도 `Mount_` 소켓 방식이다. 버기 바퀴는 `Mount_Wheel`에 연결하고 스포일러는 수동 배치한다.
- 탱크의 별도 루트 모션 리그는 `Chassis_Tank_Anim_ROOT`의 `Mount_Chassis_Shake` 아래에 차체를 넣는다.

## 2. 머티리얼과 색

두 패키지는 UV가 서로 다르다. LtMed 파츠에는 LtMed 텍스처, Spiders 파츠에는 Spiders 텍스처를 유지하고 색상 계열만 맞춘다. 제공되는 Blue/Red/Green/Yellow/White/Black 텍스처나 Grayscale을 사용한다. 보라·주황처럼 별도 색은 밝은 텍스처에 머티리얼 틴트를 조합한다.

현재 임포트된 주요 머티리얼은 URP/Lit이다. 프로젝트 전용 머티리얼은 `Assets/ProjectFiles/Art/Materials/Mechs`에 두고 원본을 덮어쓰지 않는다. Base Map·Normal·Metallic/Smoothness·Emission 맵을 유지한다. 몸체와 무기는 다른 밝기로 구분하고, 팀 구분은 작은 팀 표식과 HP 바·선택 표시로 한다.

원본 README의 Standard Specular 설명은 구형 파이프라인 기준이다. URP에서는 각 맵의 실제 채널·셰이더 프로퍼티를 확인해야 한다. README의 PSD 링크는 추가 편집용 원본이며 현재 조립에는 필요하지 않다. 외부 PSD를 내려받거나 원본 텍스처를 수정하지 않았다.

## 3. 애니메이션

- LtMed 다리: idle/simple idle, walk/run, 좌우 회전, fall forward/back, 일반 점프와 제트팩 점프가 있다. 제트팩은 start → idle → land로 나뉜다.
- Spiders: idle/walk/strafe/back/turn, death, activate/deactivate가 있다. 변형형에는 spider ↔ roller와 roller 전용 동작도 있으므로 일반 보행과 섞지 않는다.
- 기관총·포·저격포에는 발사 클립이 있다. 미니건은 레벨별 회전 속도가 달라 원본 컨트롤러를 확인해야 한다. 화염방사기·전기 무기처럼 발사 클립이 없는 파츠에는 별도 반동 표현이 필요하다.
- 유탄발사기, 배낭 포대, 연장 어깨의 fold/unfold는 접힘 동작이다. 발사나 걷기 클립으로 대체 사용하지 않는다.
- `Top_anim_weapons_bounce`는 무기를 해당 프리팹의 `Mount_weapons` 아래에 넣어 상체 흔들림을 추가하는 선택 파츠다.

현재 게임은 `Art/Animations/Mechs`의 프로젝트 컨트롤러로 Idle/Move/Attack/Death/Revive를 연결한다. 모든 Animator는 루트 모션을 끄고 unscaled time으로 재생한다. 실제 위치·피해·사망 시점은 전투 판정/재생에서만 결정한다. 관측 잔상에는 현재 움직임을 재생하지 않는다.

## 4. 현재 5종의 외형

| 캐릭터 | 역할 | 외형 방향 |
|---|---|---|
| Vanguard | HP 14, 이동 3, 근거리 강타 | 청색 중장갑 이족 다리·넓은 방패형 어깨·포 |
| Shade | HP 7, 이동 6, 은신 이동 | 보라/흑색 경량 이족 다리·작은 조종석·경량 기관총·제트팩 |
| Pyre | HP 10, 이동 4, 지속 불 지대 | 주황색 궤도 차체·쌍화염방사기·연료 배낭 |
| Binder | HP 9, 이동 4, 고정 부여 | 녹색 중형 거미 다리·전기 무기 |
| Deadeye | HP 6, 이동 2, 장거리 정밀 타격 | 황금색 경량 거미 플랫폼·긴 저격포·비대칭 상체 |

### 적용한 파츠

| 캐릭터 | 다리/차체 → 상체 | 무기·보조 |
|---|---|---|
| Vanguard | `Legs_Med` → `Shoulders_med_shield_upgrade` → `Cockpit_tractor` | `Weapon_cannon_lvl3/4`, `Backpack_container` |
| Shade | `Legs_Lt` → `Cockpit_fox` | `Weapon_machinegun_lvl2`, `Weapon_laser_lvl1`, `Backpack_jetpack_1x` |
| Pyre | `Legs_Tracks_Lvl2` → `Shoulders_lt_box` → `Cockpit_tractor` | `Weapon_flamethrower_lvl4` 2문, `Backpack_ballons` |
| Binder | `Legs_Transformer_Med`의 거미 모드 → `Cockpit_Gunbot` | `Weapon_Shock_Rifle_lvl4`, `Weapon_Shocker_lvl3`, `Backpack_Lt_Motor` |
| Deadeye | `Legs_Spider_Lt` → `Cockpit_fox` | `Weapon_Sniper_lvl5`, `Antenna_Long`, `Backpack_Lt_Motor` |

### 프로젝트에서 다시 만들기

Unity의 **TurnZero → Local Playtest → Update mech characters and portraits** 메뉴를 실행한다. 기존 `Art/Models/Vanguard·Shade·Pyre·Binder·Deadeye.prefab`의 경로와 GUID를 유지하며 모델, 애니메이션 연결, 세션 프리팹의 모델 참조와 256×256 초상화를 갱신한다. 편집한 조립을 유지하려면 생성 프리팹을 다른 경로에 복사하거나 `LocalCharacterModelAuthoring`의 조합을 함께 수정한다. 생성 메뉴는 수동으로 바꾼 생성 모델을 덮어쓴다.

프로젝트 머티리얼도 조립 설정 기준으로 갱신한다. 컨트롤러는 최초 생성 후 기존 에셋을 재사용하므로 직접 조정한 상태 전환은 유지된다. 다른 원본 클립을 쓰려면 해당 컨트롤러를 편집하거나 별도 경로에 새 컨트롤러를 만들고 조립 도구의 연결을 함께 수정한다.

`LocalCharacterModelAuthoring`은 소켓 조립·크기 정규화·게임 프리팹 연결, `MechMaterialAuthoring`은 프로젝트 전용 URP 머티리얼, `MechAnimationAuthoring`은 원본 클립을 복사한 컨트롤러를 담당한다. `LocalActorAnimation`은 재생 명령·방향·사망 외형 수명, `LocalMechTracks`는 이동 거리 기반 궤도 UV 스크롤을 담당한다. 원본 두 궤도/바퀴 스크립트는 활성화하지 않는다.

추가 비행체 모델과 제안 수치는 [CharacterProposals.md](CharacterProposals.md)에 있다. 이 프리팹은 기본 경기 설정에서 참조하지 않는다.

완성 모델 비교와 실제 게임 화면은 [출력 이미지](../output/mech-characters/2026-11-26/README.md), 실행 검증은 [Verification.md 28장](Verification.md#28-2026-11-26-모듈형-메카-모델초상화애니메이션)에 정리했다.

## 5. 편집 시 주의

움직이는 뼈와 총열을 정적 메시로 합치지 않는다. 특히 `Non_skinned` 대안과 현재 스킨드 프리팹을 혼용하기 전에 draw call과 배칭을 실제 목표 기기에서 비교한다. 원본 트랙·바퀴 스크립트는 이동량으로 회전을 구하며 역주행·보행 시 동작에 제한이 있다는 README 설명이 있다. 전투 이동 규칙을 이 스크립트나 애니메이션 루트 모션에 맡기지 않는다.
