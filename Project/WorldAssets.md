# 월드 소품과 전장 외곽 에셋

아이템·설치물·기지의 표시 모델과 전장 밖 장식을 Synty Polygon Sci-Fi City 및 Mech Constructor Spiders로 구성했다. 논리 타일·이동/공격/시야 차단·장비 수치·설치/획득 규칙은 그대로다.

## 적용 모델과 출처

| 용도 | 원본 프리팹 | 프로젝트 프리팹 |
|---|---|---|
| 제작 재료 보급 상자 | Synty `Props/SM_Prop_Crate_Military_01` | `Prefabs/World/Craftmaterial.prefab` |
| 포탈 입구·출구 | Synty `Props/SM_Prop_Pillar_03`, `Props/SM_Prop_ControlPanel_02` + Mech Spiders `Top_Weapon_Platform` | `Prefabs/World/PortalEntrance.prefab`, `PortalExit.prefab` |
| 시야 관측기 | Synty `Props/SM_Prop_Antenna` + Mech Spiders `Backpack_Lt_Motor` | `Prefabs/World/VisionBeacon.prefab` |
| 기지 지휘 코어 | Synty `Buildings/SM_Bld_Power_03`, `Props/SM_Prop_ControlPanel_02` + Mech Spiders `Backpack_Med_Frame`, `Antenna_Short` | `Art/Models/Base.prefab` |
| 기존 탄환 모델 보관본 | Mech Spiders `Projectile_Bullet` | `Prefabs/World/Projectile.prefab` |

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

- 기존 맵 바닥은 그림자를 받는 `Art/Shaders/BattlefieldFloor.shader`와 Battlefield 재질을 사용한다. 패널 아틀라스의 대비 0.4·채도 0.4를 적용하며 시야별 밝기는 `LocalTileView`에서 정한다. 데크를 2.98 폭으로 표시해 3 단위 Grid의 검은 틈을 줄인다. 콜라이더·논리 좌표는 그대로다.
- 메카·기지·아이템·장치의 전경용 재질은 `Art/Materials/Readability`에 분리한다. `ReadableObject.shader`는 URP PBR 조명과 기존 알베도·노멀·금속/거칠기·가림·발광 맵을 사용하고, 시선과 표면 법선으로 계산한 약한 림을 더한다. 전경 재질이 외곽 장식의 재질을 덮어쓰지 않는다.
- 세션의 `Object Fill Light`는 강도 0.35의 차가운 공유 방향광이다. 42도·강도 1.8의 따뜻한 주광과 함께 사용하며 보조광은 추가 그림자를 만들지 않는다. 오브젝트마다 개별 광원을 만들지 않는다.
- `GroundShadow.shader`는 발밑 Quad 한 장에 부드러운 원형 감쇠를 그린다. Unlit 바닥에서도 보이며 충돌체·입력·실시간 그림자 계산이 없다. 캐릭터 이동과 함께 따라가며 선택·행동 표시와 독립적이다.
- 보급 상자에는 짧은 황금색 위치 핀, 포탈에는 상단 가동등, 관측기에는 센서 표시, 기지에는 코어 표시를 더한다. 새 장치 표시도 기존 `Ready effect`와 팀/아이템 색을 따른다.
- 잔상과 미관측 상대 장치는 `_Readability`를 0으로 두어 재질 림·발광을 끄고 접지 그림자도 숨긴다. 미가동 장치에는 가동등을 표시하지 않는다. 현재·과거·미탐색 시야 구분과 기존 선택·행동 강조는 유지한다.

단계별 구현 방법과 같은 구도의 비교 이미지는 [가독성 작업 보고서](../output/world-readability/2026-11-28/README.md)에 둔다.

### 2026-12-12 렌더링·카메라 개선

- `LocalBattleRenderingAuthoring`이 PC 그림자 거리 140·4096 주광 그림자와 Mobile 거리 110·2048 그림자를 설정한다. 두 파이프라인의 Render Scale은 1.0이다.
- 전투 카메라는 SMAA High와 `BattleVolumeProfile`의 ACES·약한 Bloom·색 보정을 사용한다. HUD는 Overlay Canvas로 후처리에서 분리한다. MSAA와 후처리 조합에서 발생한 청록색 색 오염을 피해 MSAA는 사용하지 않는다.
- 전투 씬은 위·수평·아래가 구분된 환경광과 정적인 스튜디오 반사 큐브맵을 사용한다. 반사에 미관측 유닛이나 지형의 현재 상태를 넣지 않는다.
- Cyberpunk 재질은 원본 ARM의 R=AO·G=거칠기·B=금속성을 보존한다. 콘크리트는 거칠기 배율을 최소 1.4로 하고 노멀 강도를 0.45로 낮춰 바닥의 젖은 광택과 잡음을 억제한다. 금속은 원본 표면 차이를 유지한다.
- `ReadableObject`와 바닥 셰이더에 SSAO 수신을 연결한다. 시야 밖 타일의 금속 반사·광택·발광은 시야 단계에 맞춰 낮추고, 메카의 관측 잔상은 기존 `_Readability` 제어를 따른다.
- 카메라 최소·최대·시작 거리를 전체 필드 기준 0.14·0.28·0.28배로 줄인다. 1600×900의 기존 기본 전투 구도에서 약 27~54가 21~42로 줄어드는 값이며, 화면 비율에 따라 실제 거리는 달라진다.
- 갱신 메뉴는 기존 **Apply battlefield readability**에 연결한다. **Apply battle rendering**은 렌더 설정·조명·환경만 다시 적용한다. 수정 전후 원본은 [렌더링 개선 보고서](../output/graphics/2026-12-12/README.md)에 둔다.

`Projectile.prefab`의 기존 모델은 보존한다. 현재 전투 재생의 투사체는 아래 Synty 이펙트 라이브러리의 캐릭터별 프리셋을 사용한다.

## Synty 전투 이펙트 — 2026-12-05

추가 VFX 팩은 `Assets/External/Synty/PolygonParticleFX`만 사용한다. 원본 프리팹·재질은 수정하지 않고, 중첩 프리팹을 `Assets/ProjectFiles/Prefabs/Effects`에 생성한다. `Data/BattleEffects.asset`은 캐릭터별 이동/포구/일반 투사체/착탄/스킬/사망/부활과 공통 효과를 참조하며 `LocalBattleConfiguration.Effects`로 연결한다.

현재 게임 프리셋은 51개, 관측 마스크용 공유 재질은 29개다(2026-12-08 보정 포함). 최초 전장 검토 이미지와 재현 범위는 [작업 이미지 안내](../output/battle-effects/2026-12-05/README.md)에 둔다.

아래는 실제 연결한 효과다. `FX_*.prefab`은 원본 이름이며 게임 프리셋은 크기·색·방출량·반복·수명을 조정한다. 사거리·피해·AP·쿨다운·공격 횟수는 바꾸지 않는다.

| 발생 대상 | 발생 상황 | 발생 효과/표현 | 사용 원본 에셋 |
|---|---|---|---|
| Vanguard | 이동 스텝 | 발밑의 무거운 회색 먼지 | `FX_Dust_Small_01` |
| Shade / Binder / Deadeye | 이동 스텝 | 작고 짧은 발끝 먼지 | `FX_Dust_Small_01` |
| Pyre | 이동 스텝 | 궤도 밑을 따라가는 낮은 먼지 | `FX_Trail_Dust_01` |
| Vanguard | 일반 공격 | 포구 섬광 → 청백색 포탄 → 중심 폭발 | `FX_CannonShot_01`, `FX_ArtilleryShell_01`, `FX_Explosion_01` |
| Shade | 일반 공격 | 작은 포구 섬광 → 보라색 펄스탄 → 작은 착탄 | `FX_Gunshot_01`, `FX_Hexagon_01`, `FX_Impact_Small_01` |
| Pyre | 일반 공격 | 화염 포구 → 소이탄 → 순간 화염 폭발. 지속 지대 없음 | `FX_Fire_Explosion_01`, `FX_Fireball_01` |
| Binder | 일반 공격 | 전기 포구 → 녹색 펄스탄 → 방전. 고정 부여 없음 | `FX_Electricity_02`, `FX_Hexagon_02` |
| Deadeye | 일반 공격 | 포구 섬광 → 가는 탄도 → 금속 착탄 | `FX_Gunshot_01`, `FX_Gunshot_Sniper_Line_01`, `FX_Impact_Metal_01` |
| Vanguard | 강타 스킬 | 일반 공격보다 굵은 포탄과 큰 중심 폭발 | `FX_CannonShot_01`, `FX_ArtilleryShell_01`, `FX_Explosion_01` |
| Shade | 은신 시작/종료 | 보라색 입자 수렴. 관측 가능한 기체는 디더 광학 위장/복귀 | `FX_PowerDraw_01`, 프로젝트 `ReadableObject.shader`의 `_Cloak` |
| Pyre | 화염 지대 스킬 | 소이탄의 높은 비행 궤적과 화염 착탄 | `FX_Fireball_01`, `FX_Fire_Explosion_01` |
| Binder | 고정 스킬 | 큰 전기 구체와 넓은 방전 | `FX_Fireball_01`의 녹색 변형, `FX_Electricity_01` |
| Deadeye | 정밀 타격 스킬 | 일반탄보다 굵고 밝은 탄도와 한 타일 집중 착탄 | `FX_Gunshot_Sniper_Line_01`, `FX_Impact_Large_01` |
| 관측 가능한 공격 범위 | 중심 외 영향 타일 | 작은 바닥 반응으로 맨해튼 범위와 벽에 잘린 영역 표시 | `FX_Impact_Small_01` |
| 공격자 미관측 공격 | 공개된 착탄 영역 | 공격자별 포구/투사체 생략, 중립 착탄만 표시 | `FX_Impact_Small_01` |
| 캐릭터 / 기지 / 설치물 | 실제 공개 피해 적용 | 대상 표면의 짧은 금속 스파크. 피해 이벤트에 동기화 | `FX_Impact_Metal_01` |
| Vanguard | 사망 확정 | 넘어짐을 보조하는 짧은 내부 폭발 | `FX_Explosion_01` |
| Shade / Binder | 사망 확정 | 보라색/녹색 전기 소멸 | `FX_Electricity_02` / `FX_Electricity_01` |
| Pyre / Deadeye | 사망 확정 | 화염 폭발 / 금속 스파크 | `FX_Fire_Explosion_01` / `FX_Impact_Metal_01` |
| 캐릭터 | 공개된 부활 실행 | 발밑에서 재가동 빛·회전 링 상승. 기존 복귀 애니메이션과 결합 | `FX_LevelUp_01` |
| 고정 대상 | 다음 턴 적용 대기 | 옅은 발밑 육각 링 | `FX_Hexagon_01` |
| 고정 대상 | 활성 / 만료 | 밝은 발밑 육각 링과 전기 / 상태 종료 시 즉시 제거 | `FX_Hexagon_01`, `FX_Electricity_01` |
| 불타는 지대 | 유효 기간 | 실제 타일 범위에 낮은 반복 불꽃과 지속 테두리 | `FX_Fire_Small_03` |
| 불타는 지대 | 후속 턴 피해 페이즈 | 짧은 불꽃 맥동. 시전자 포구/투사체 없음 | `FX_Fire_Small_03` |
| 불타는 지대 | 만료 | 반복 화염과 해당 마스크 제거 | 동일 반복 효과의 수명 종료 |
| 포털 입출구 | 설치 중 | 낮은 작업 스파크. 기존 남은 턴 표시 유지 | `FX_Sparks_01` |
| 포털 입출구 | 턴별 진행 / 완성 | 진행 반응 / 활성화 육각 펄스 | `FX_Hexagon_02` |
| 포털 입구 | 완성 후 작동 대기 | 얇은 포털과 전기 | `FX_Portal_Thin_01` |
| 포털 출구 | 완성 후 작동 대기 | 둥근 포털과 전기 | `FX_Portal_Round_01` |
| 포털 이용 캐릭터 | 출발 / 도착 | 입자 수렴 / 확장. 기체는 중간 공간을 횡단하지 않고 소멸·재등장 | `FX_PowerDraw_01`, `FX_Swirl_Fast_01` |
| 포털 쌍 | 파괴 / 연결 해제 | HP가 소진된 장치는 작은 폭발, 연결만 해제된 쪽은 수렴·소등 | `FX_Explosion_01`, `FX_PowerDraw_01` |
| 위치 교환 대상 쌍 | 유효 교환 실행 | 각각 출발·도착 입자와 순간 전환 | `FX_PowerDraw_01`, `FX_Swirl_Fast_01` |
| 시야 관측기 | 설치 완료 / 작동 중 | 활성화 펄스 / 장치 주변의 낮은 육각 스캔 | `FX_Hexagon_02` |
| 시야 관측기 | 파괴 | 작은 폭발 후 작동 효과 제거 | `FX_Explosion_01` |
| 기지 | 평소 / 파괴 | 코어 주변의 작은 에너지 흐름 / 큰 폭발 | `FX_PowerDraw_01`, `FX_Explosion_Large_Dark_01` |
| 제작 재료 상자 | 관측 중 새 생성 / 대기 | 작은 육각 등장 / 낮은 금색 반짝임 | `FX_Hexagon_01`, `FX_Sparkles_Small_01` |
| 제작 재료 상자 | 관측된 획득 | 짧은 수렴 입자. 원래 필드 제거와 인벤토리 수량 갱신 유지 | `FX_ExperienceGain_01` |
| 생존 아군 | 장비 제작·교체 확정 | 기체 주변의 작업 스파크 | `FX_Sparks_01` |

### 정보 표현을 유지한 항목

| 대상/상황 | 유지한 표현 | Synty 파티클로 대체하지 않은 이유 |
|---|---|---|
| 이동 가능 타일, 사거리, 피해 범위, 부활/설치 지정 | 기존 타일 마스크·윤곽 | 실제 유효 타일과 벽 차단을 정확하게 전달 |
| 예약 경로·실제 이동 기록·도착점 | 기존 선과 마커 | 캐릭터별 선택 강조, 숨은 구간 단절, 포털 양 끝 기록 유지 |
| 마지막 관측 실루엣 | 어두운 정지 모델·관측 경과 | 현재 행동·위치·HP를 공개하지 않음. 배기·빛·파티클 없음 |
| 선택·예약·AP·쿨다운·인벤토리·턴 안내 | 기존 HUD와 필드 강조 | 이미 읽을 수 있는 정보를 큰 효과로 중복하지 않음 |
| 관측기 시야/간파 범위 | 기존 관측·타일 정보 | 장치 주변의 장식 스캔이 실제 반경이나 벽 너머 간파를 뜻하지 않음 |

### 수명과 공개 기준

- 공격 착탄은 `ActionSeconds / 2` 뒤 판정을 적용하는 `ImpactRequested`, 대상 피격은 양수 피해의 `HitRequested`에 연결한다. 빈 타일 착탄으로 몸체 피격이나 피해 흔들림을 추가하지 않는다.
- 캐릭터 사망 효과는 사망 확정 전후 상태의 변화에 한 번만 반응한다. 숨은 적의 공개 사망 카드 갱신만으로 옛 위치에 사망 모델/입자를 재생하지 않는다.
- 반복 효과는 공개 가능한 현재 상태를 기준으로 생성·교체·제거한다. 과거 관측 아이템·장치에는 실시간 작동 효과가 없으며 재관측이나 시점 전환으로 설치 완료 효과를 소급 재생하지 않는다.
- `ObservedParticle.shader`는 인스턴스별 타일 마스크로 입자·잔광·보조 범위를 픽셀 단위로 제한한다. 입자 중심을 기준으로 제거하면 허용 셀 안의 잔광까지 사라지므로 별도 중심 제거는 하지 않는다. 적 투사체는 공개된 경로와 착탄 구간만 표시한다.
- 원본의 충돌·서브 이미터·개별 동적 광원을 끄고 입자 수와 수명을 제한한다. 원본 투사체의 자체 폭발/충돌에 피해 시점을 맡기지 않는다.
- 투사체의 짧은 잔광은 Synty `FX_Additive_Soft_01` 재질을 기반으로 한 TrailRenderer를 사용하며 파티클과 동일한 타일 마스크를 적용한다.
- 새 경기·시점 전환·재바인딩에는 효과와 관측 스냅샷을 비운다. 빠른 재생에서는 일회성 효과를 생략/제거하고 최종 반복 상태를 맞춘다.

**재생성:** `TurnZero → Local Playtest → Apply Synty battle effects`. 전체 로컬 전장 생성에도 연결했다. 개별 시각 튜닝은 생성된 프리셋과 라이브러리에서 확인할 수 있으며, 재생성하면 저작 도구의 기본값으로 돌아간다.

검사 결과와 실제 화면은 [Verification.md 38장](Verification.md#38-2026-12-05-synty-전투-이펙트)에 기록한다. 게임 프리셋 검토용 이미지는 [효과 미리보기](../output/battle-effects/2026-12-05/effect-contact-sheet.png)다.

### 시뮬레이션 가독성 보정 — 2026-12-08

R-UI-35 / DEC-160. 작은 투사체·착탄이 기본 게임 카메라에서 묻히는 문제를 보정했다. Synty 원본 참조와 재질의 관측 마스크는 유지하며 일반 공격/스킬 프리셋의 크기·방출·입자 수명·잔광을 조정했다. 원본 재질/서브 이미터/동적 광원을 무조건 복원하지 않는다.

| 대상/상황 | 현재 표현과 수치 |
|---|---|
| 일반/스킬 투사체 | 특히 Pulse 0.14→0.45, Shock 0.22→0.45, Precision 0.4→0.7 크기. 작은 원본 메시도 발사체 중심이 최소 0.55 월드 단위가 되도록 입자 크기를 보정. 잔광 0.075→0.22초, 최소 폭 0.035→0.16 월드 단위 |
| 방출·수명 | 기존 지속 방출량의 일괄 0.5배 처리를 제거. 입자 수 상한은 반복 64/일회성 256, 입자 수명 배율은 투사체 0.3~0.5/기타 0.5~1.1/반복 0.5~1.4 |
| 공격자/방향 | 기존 행동 원·포구·잘 보이는 투사체/잔광. 별도 방향 화살표와 머리 위 ATTACK/SKILL 문구 없음 |
| 공격 범위 안내 | 재생되는 공격의 실제 중심에서 기본 십자/마름모 전체를 표시. 필드 경계에서만 자르고 시야·벽에는 제한하지 않음. 중심 타일을 더 밝게 표시하며 전용 재질은 깊이 검사 Always. 실제 피해/임시 시야/입자 마스크와 구분. 금색→판정 시 주황색, 이후 1.7초 유지/마지막 0.35초 페이드 |
| 대상 피격/결과 | 실제 HitRequested에서 금속 스파크 0.8초·기체 섬광 0.35초와 `-5` 같은 피해 숫자만 표시. 알려진 대상은 남은 HP까지의 손실량, 새 관측은 공개 피해값을 사용. HP 변화/격파/빗나감 문구와 연결선/피격 원 없음. 숫자는 1.7초 유지하며 서로 겹치지 않게 배치 |
| 전장 캐릭터 번호/HP | HP 바 왼쪽에 어두운 바탕·팀색 테두리 번호 프레임. 기존 머리 위 번호/HP 수치는 숨김. 활성 ROOT·STEALTH는 HP 바 위에 표시하며 동시 상태는 두 줄로 배치하고 시작 전·해제 후에는 숨김. 바와 프레임을 함께 캐릭터 중심에 정렬하고 기존 HP 눈금 유지 |
| 소형/전기 착탄 | Pulse/Shock/Precision/Lockdown/Rail 착탄에 `FX_Cartoony_Rings_01`을 중첩해 중앙 충격을 보강 |
| 화염/고정 | 화염을 작은 구체 대신 불꽃 메시 `FX_Fire_Small_03`으로 교체. 원본 메시가 폭 0.12/높이 0.21 단위이므로 입자 크기를 30배 보정한다. 방출 초당 4개·시작 알파 0.55로 과도한 중첩을 줄인다. 고정 대기 0.65→1.1/활성 0.45→0.8 크기. 화염·고정에 지속 사각 테두리 추가 |

이동/상시 효과의 크기는 유지한다. 정확한 예약 사거리·경로·실루엣·선택 HUD도 기존 표시를 사용한다. 신규 바닥 테두리/링 재질을 포함해 파생 재질은 29개이며 게임 프리셋은 51개다. 기본 행동 예고/실행/결과 시간은 DevelopmentPlan 5.6.1에서 관리한다. [검증 기록](Verification.md#39-2026-12-08-시뮬레이션-이펙트-가독성), [실제 재생 검토](../output/battle-effects/2026-12-08/README.md).

광역 공격은 타일마다 입자를 복제하지 않는다. 범위 메시로 공격 영역을 안내하고 중앙 착탄 및 실제 맞은 대상에 효과를 집중해 첫 재생의 생성 지연과 입자 중첩을 줄였다. DEC-161 이후 안내의 전체 기하범위와 벽에 제한되는 실제 피해 영역은 구분한다.

2026-12-08 / DEC-161에서 방향선과 머리 위 문구를 간소화하고 전체 기하범위 안내와 왼쪽 번호 프레임으로 바꿨다. 전체 범위가 표시되어도 숨은 적·HP·실제 피해·임시 시야는 새로 공개하지 않는다. [최신 재생 검토](../output/battle-effects/2026-12-08/simplified/README.md).

## Cyberpunk Depot — 2026-12-09

DEC-163 / R-UI-36. Courtyard와 같은 20×30 지형 판정을 별도 데이터로 복제한다. 2026-12-10 / DEC-167에서 로비 첫 번째이자 기본 선택으로 옮겼으며 순서는 Cyberpunk Depot → Courtyard → Moss garden → Slate keep다. 기존 3개 맵과 모델은 보존한다. 새 프리팹은 `Art/CyberpunkCity/Models`에 둔다.

| 용도 | 사용한 CyberpunkCity 모델 | 표현 |
|---|---|---|
| 바닥 | SM_FloorCube, M_Concrete_02 | 평평한 콘크리트 바닥. 조명·그림자를 받는 URP 재질 |
| 벽 | SM_Building_Wall_C/G, SM_Building_Column_C, SM_Roof_Wall_600, SM_FloorCube | 인접 타일의 내부 외벽을 생략하고 바닥·지붕을 연결한 건물 하부. 창 유리는 낮은 청회색 |
| 낮은 장애물 | SM_Roof_Wall_600, SM_Building_Column_C, SM_FloorCube | 낮은 콘크리트 차단벽과 받침·보강대 |
| 외곽 도시 | SM_MERGED_BP_Building9, SM_House_Shop_A_Front, SM_Plate_01 | 필드 밖 건물과 주변 데크. 추가 충돌체 제거 |
| 기지 | SM_Roof_Square_Cap, SM_Block_Rest_03, SM_Vent_Square_C, SM_Building_Column_C | 사각 기반·장갑 본체·상부 지휘 타워·네 방향 보조 설비. 포털의 원형 모델은 사용하지 않음 |
| 포털 입구/출구 | SM_Magnet_A | 낮은 원형 전송 패드. 안으로 모이는/바깥으로 퍼지는 방향 표시와 수평 작동 이펙트 |
| 시야 관측기 | SM_Lamp_Low, SM_FloorCube | 짧은 원통형 램프와 받침. 완성 시 팀색 센서 렌즈와 기존 스캔 효과 |
| 제작 재료 | SM_Block_Rest_03, SM_DumpsterCap, SM_Roof_Square_Cap, SM_Building_Sup_E, SM_Building_Column_C | 보강 뚜껑·손잡이·잠금장치·금색 표식이 있는 금속 보급 상자 |

원본 `External/HIVEMIND/CyberpunkCity/HDRP(Default)`에는 HDRP 자료와 일부 URP 자료가 섞여 있고 `URP/CyberpunkCityURP.unitypackage`가 별도 제공된다. 패키지의 재질/그래프는 원본과 GUID가 같으므로 그대로 중복 임포트하지 않는다. `Tools/Checks/ImportCyberpunkUrp.ps1`은 재질·Shader Graph·Sub Graph 281개를 `Art/CyberpunkCity/URPSource`로 새 GUID와 함께 복사하고 메시·텍스처는 기존 임포트 자료를 재사용한다. 외부 원본 파일은 덮어쓰지 않는다. 재실행에는 `output/cyberpunk-city/2026-12-09/urp-package-paths.json`의 패키지 경로 목록을 사용한다.

실제 게임 모델에는 해당 URP 재질의 BaseMap·NormalMap·EmissionMap과 바탕색을 읽어 `TurnZero/Readable Object`의 URP PBR 재질로 구성한다. 금속/매끄러움·림·발광 강도를 낮춰 전장 정보를 가리지 않게 한다. 맵 모델은 HIVEMIND 메시·텍스처만 사용하며 팀색/상태 면은 게임 자체의 단순 메시다. 캐릭터는 기존 Mech Constructor, 전투 입자는 기존 Synty를 유지한다. 도시 팩에는 메카나 전투 VFX의 대체 자원이 없다.

`FieldAppearance`에 바닥 재질과 기지·아이템·설치물의 선택적 참조를 두어 맵 선택과 함께 적용한다. 기존 세 맵은 null 참조로 기존 모델을 사용한다. 비교 맵은 별도 지형 데이터에 64개 장애물의 LocalTileView를 저작하고 기존 painted 모델 경로를 사용한다. 공용 타일 사본의 기존 메시/재질을 교체하고 프리팹 연결을 풀어 Synty 모델을 참조하지 않는다. 나머지 536개 셀은 지형 판정만 저장한다. 재생성 메뉴는 **TurnZero > Local Playtest > Create Cyberpunk comparison field**다. 순서만 기본값으로 맞추는 메뉴는 **Use Cyberpunk as default field**다. 재생성 시 Courtyard 원본은 에셋 경로로 찾으며 맵 장식 도구는 배열 순서와 무관하게 Cyberpunk를 제외한 기존 3종만 대상으로 한다.

### 연결형 도시 장애물·램프형 관측기

2026-12-09 / DEC-164. 벽 40개·낮은 장애물 24개의 판정 위치는 유지한다. 벽은 상하좌우 연결을 저작 시 계산해 필요한 9종의 외벽 조합을 만들고, 내부 경계에는 외벽·난간을 세우지 않는다. 건물의 지붕과 받침은 3×3 타일 안에 맞추며 추가 충돌체 없이 기존 바닥 포인터 판정을 사용한다. 높은 벽은 약 2.28, 낮은 차단벽은 약 0.84 월드 단위로 구분한다. 이 단계에서는 기지·포털·아이템 모델을 유지했으며 아래 DEC-165에서 후속 교체했다. 필드 밖 건물은 앞선 구성을 유지한다.

관측기는 SM_Lamp_Low의 전체 비례를 살린 1.65 높이의 본체와 팀색 렌즈를 사용한다. 설치 중 렌즈를 숨기고 완성 후에는 기존 readyEffect·관측 규칙과 스캔 VFX를 따른다. 새 회전 애니메이션이나 동적 광원은 추가하지 않는다. 실제 게임 화면과 확대 모델은 [디자인 검토](../output/cyberpunk-city/2026-12-09/connected/README.md)에 둔다.

### 기지·포털·제작 재료 통일

2026-12-09 / DEC-165. 공조 설비 기지와 제작 모듈, 콘크리트 문틀 포털을 교체했다. 기지는 지름 2.7의 원형 기반과 중앙 팀색 코어·상단 팀색 표시·네 개 보호 프레임으로 구성하며 높이는 약 1.56으로 월드 HP 문구 아래에 둔다. 포털은 지름 2.4, 높이 약 0.31의 낮은 패드이며 입구는 안쪽, 출구는 바깥쪽을 향하는 꺾쇠로 구분한다. 제작 재료는 폭 1.05의 금속 받침 위 금색 셀 세 개로 구성한다. 신호·셀은 게임 자체의 단순 메시와 음영을 받는 Device signal 재질을 사용한다.

포털의 기존 Synty 입구/출구 프리셋을 새 `Art/CyberpunkCity/Effects` 래퍼 안에서 90도 눕히고 0.7배로 줄였다. 포털 면은 HorizontalBillboard로 맞추고 월드 공간의 전기 트레일은 이 래퍼에서만 숨긴다. FieldAppearance의 PortalEntranceEffect·PortalExitEffect를 완성된 포털에만 적용한다. 설치 중 효과와 기존 맵의 VFX는 원래 프리셋을 유지하며 관측 마스크·숨김·경기 종료 정리도 기존 경로를 따른다. 모델에는 새 충돌체나 동적 광원을 추가하지 않는다. [전체 장치 디자인·게임 화면](../output/cyberpunk-city/2026-12-09/devices/README.md).

### 지휘 기지·보급 상자와 포털 방향 보정

2026-12-09 / DEC-166. DEC-165의 원형 기지와 재료 셀은 위의 사각 지휘 기지와 금속 보급 상자로 교체했다. 기지의 기반은 2.95×2.95, 높이는 약 3.13으로 이전 원형 기지의 약 두 배다. 재사용 부품에는 M_Steel_03을 적용해 재질을 통일하고 포털의 SM_Magnet_A는 기지에서 제거했다. 기지 HP 문구는 모델 윗면보다 0.35 위에 두되 기존 저작 높이보다 낮추지 않으며 맵 복원 때 다시 맞춘다.

보급 상자는 폭 1.5, 깊이 1.05, 높이 약 1.07이다. 금속 본체·곡면 뚜껑·보강대·모서리 기둥·손잡이와 금색 잠금장치를 사용한다. 지형 점유와 획득/인벤토리 규칙은 기존 재료 아이템과 같다.

포털 꺾쇠의 막대 회전 부호가 반대여서 꼭짓점이 뒤집히던 오류를 수정했다. IN 네 방향 모두 중심 쪽, OUT은 바깥쪽을 향한다. 두 막대의 끝점을 이용해 실제 꼭짓점과 꼬리의 중심 거리를 비교하는 회귀 검사로 확인한다. [최신 디자인·실제 게임](../output/cyberpunk-city/2026-12-09/revision-2/README.md).

## Relay Foundry — 2026-12-17

DEC-173. 로컬 성능·재질·모델 구성 조사에 따라 새 전장은 Synty Sci-Fi City를 사용한다. Mech Constructor와 Synty Particle FX는 유지하고 HIVEMIND 모델은 이 맵에 혼합하지 않는다. [비교와 선택 근거](AssetSelection.md).

`Art/RelayFoundry`에 모델·공유 재질·병합 메시·전용 팔레트를 둔다. 20×30의 GameObject Brush 지형과 연속된 외곽 서비스 데크·창고·관로·전력 설비를 만들었다. 배경은 재질별 2개 렌더러이며 지형이나 경기 판정을 담당하지 않는다.

| 용도 | 주요 원본과 형태 |
|---|---|
| 기지 | Power_01/04·제어 패널·플랫폼을 조합한 높은 지휘 원자로 |
| 제작 재료 | Box_RobotParts_01의 열린 부품 상자·금색 잠금/위치 표시 |
| 관측기 | Antenna·Pillar_03·팀색 센서 렌즈 |
| 포탈 | 낮은 Pillar_03 패드·입구는 안쪽/출구는 바깥쪽 꺾쇠·수평 Synty 효과 |
| 벽/엄폐 | Power_02 차폐 설비 / Barrier_03 낮은 장벽 |
| 주변 배경 | Warehouse_01·Power_02/03·Pipes_03·상자·안테나·제어 단말 |

상태 표시는 Ready effect 아래 하나의 병합 렌더러이며 설치·관측·파괴 수명은 기존 LocalWorldMarkerView를 따른다. Inspector의 Edit Terrain Tilemap은 공용 GameObject Brush와 FoundryPalette를 연다. 생성 메뉴는 **TurnZero → Local Playtest → Create Relay Foundry field**이며 수동 수정한 생성물은 재생성 전에 별도 보관한다. 기존 네 맵과 기본 선택을 보존한다. [실제 화면과 검사](../output/asset-review/2026-12-17/README.md).
