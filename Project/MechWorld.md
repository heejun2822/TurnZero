# 메카 전장 환경 키트

최신 시야·격자 검수는 [곡선 시야·연속 격자 비교](../output/grid-contour/index.html)와 [검수 내역](../output/grid-contour/Report.md)을 사용한다. 아래 단계별 갤러리는 제작 이력을 보존한다.

마지막 관측 적의 기억 상태바·실루엣은 [적 기억 표시 비교](../output/enemy-memory/index.html)에서 상태바 단독안과 결합안을 비교한다. 기존 체력바 프레임·번호·시간 아이콘을 재사용하며 현재 숨은 HP는 표시하지 않는다.

Mech Constructor 캐릭터와 함께 사용하는 PC 우선 환경이다. 시가지·우주정거장·사막·정글의 4개 전장을 추가하며 기존 전장은 비교용으로 유지한다. 보유한 Mech Constructor LtMed·Spiders와 Polygon Sci-Fi City의 파츠를 추출해 Blender에서 새 형상과 조합했다. 외부 AI 서비스·추가 구매는 사용하지 않는다. 캐릭터의 리그·애니메이션·전투 능력치는 유지한다.

## 아트 방향과 구성

두꺼운 장갑, 가공된 모서리, 냉각부·구조 프레임·잠금장치, 절제된 발광부를 공통 디자인으로 사용한다. 환경의 모든 표면을 금속으로 만드는 대신 시가지는 콘크리트·아스팔트, 정거장은 금속 데크, 사막은 모래·노출암, 정글은 흙·바위·식생을 사용해 메카의 금속과 구분한다.

| 테마 | 로비 이름 | 필드와 배경 |
|---|---|---|
| Urban | 철공 지구 / Ironworks District | 도로·배수구, 방호벽, 보강 벽체, 주거 블록·정비 갠트리 |
| Station | 궤도 주조소 / Orbital Foundry | 강철 데크·그레이팅, 설비 엄폐, 격벽, 도크·컨테이너 |
| Desert | 녹바람 분지 / Rustwind Basin | 모래, 낮은 암석·잔해, 큰 암반, 외곽 절벽·보급 시설 |
| Jungle | 초록 중계지 / Verdant Relay | 젖은 흙, 쓰러진 나무·바위, 큰 암벽·뿌리, 야자수·절벽 |

현재 Blender 원본은 72종이다. 기존 단일 셀·소품·배경 36종과 연결형 대형 모델 36종이며, 대형 모델에서 잘라낸 게임용 메시 120종을 함께 내보낸다. 파일 수가 곧 서로 다른 창작 모델 수는 아니다.

| 소품 | 프리팹 이름 | 연결 |
|---|---|---|
| 생산·통제 기지 | CommandFoundry | 격납고 문·제어실·냉각 설비·안테나. 본체 크기에 맞춘 입력용 BoxCollider |
| 바닥 전송문 | PortalEntrance / PortalExit | TransferPad 원본과 입출구 방향 표시. 기존 가동·공개 상태 및 포탈 효과 재사용 |
| 시야 구조물 | SensorMast | 레이더 배열·안테나·지지대. 기존 시야 관측기 상태 재사용 |
| 장비 제작 아이템 | SalvageCrate | 잠금장치와 손잡이를 가진 보급 상자. 기존 제작 재료 아이템에 연결 |
| 장비 강화 모델 | ReactorModule | 터빈·냉각핀·제어부를 가진 교체용 동력 모듈. 모델/프리팹 제공이며 강화 게임 규칙을 새로 추가하지 않음 |

원본 키트의 삼각형 합계·재질·치수와 실제 재사용 내역은 `Art/MechWorld/Manifest.json`에서 확인한다. 이 합계를 한 프레임의 삼각형 수나 GPU 비용으로 해석하지 않는다. 자체 표면 14개는 각 512×512 Albedo·Normal·Surface 맵을 공유하며, 재사용 메카 파츠는 LtMed·Spiders의 기존 UV와 원본 노멀·금속/매끈함 맵을 유지하는 2개 재질 세트를 추가로 사용한다.

## 여러 칸 타일의 구현

**게임 판정의 1칸 격자와 아트의 배치 단위를 분리한다.** 현재 논리 필드는 20×30, 간격 3이다. 평지는 이동·설치 가능, 낮은 장애물은 이동·설치 불가 및 시야 통과, 벽은 이동·설치 불가 및 시야 차단이라는 기존 `TerrainKind` 판정을 그대로 사용한다.

스탬프는 점유 칸의 좌표와 각 칸의 3D 프리팹을 가진다. 각 테마·지형 종류마다 아래 4개 형태를 제공하므로 총 48개 정의가 있다.

```text
Single       Domino       L3          Plus5
■            ■ ■          ■           ■
                          ■ ■       ■ ■ ■
                                      ■
```

- `TerrainStampDefinition`: 안정적인 `AssetId`, 점유 좌표 배열, 전체 외형 `CompleteModel`, 시야 처리용 셀 프리팹. 5칸 이외의 모양도 좌표 배열과 연결형 모델로 추가할 수 있다. 원점 `(0,0)`을 포함하고 좌표는 중복되지 않아야 한다.
- `TerrainStampBrush`: 전체 점유 영역을 먼저 검사한 뒤 배치한다. 경계 밖이면 일부만 칠하지 않고 작업 전체를 생략한다. 90도 회전·팔레트에서 선택·Undo를 지원한다.
- `FieldStampCell`: 같은 배치의 셀을 묶는 ID, 기준 칸 `Anchor`, 회전, 원본 정의를 보관한다. 스탬프의 어느 칸을 지우거나 덮어써도 같은 묶음을 정리하며 남는 칸은 평지로 복원한다.
- 저장 결과는 여전히 Tilemap 바로 아래의 칸별 `FieldTerrainCell`·`LocalTileView`다. 기존 `FieldDefinition`·이동·설치·시야 판정과 칸별 안개 표현을 교체하지 않는다.

큰 타일은 **처음부터 하나로 연결된 몸체를 가진 모델**이다. Blender에서 전체 선체·지형을 만들고, 내부 칸 경계를 가로지르는 배관·장갑·표면 UV를 유지한 상태로 정확한 칸 경계에서 분할한다. 게임에서는 이 조각을 칸별 시야 처리에 사용하므로, 전체가 보이면 하나의 구조물이고 일부만 관측되면 해당 부분만 기존 안개 표현을 따른다. 한 칸짜리 완제품을 여러 번 복사한 모델과 구분된다. `CompleteModel`은 전체 외형 미리보기와 향후 배치 미리보기에 사용할 수 있는 프리팹이다.

격자와 관계없는 공장·절벽·자유 배경은 배경 계층에 둔다. 전장 내부는 연결형 모델을 분할하는 방법으로 기존 칸별 시야와 입력 구조를 재사용한다. 비정형 셀이나 가변 간격 격자로 변경하면 이동 거리·사거리·클릭·시야 계산까지 달라지므로 사용하지 않는다.

### 향후 플레이어 필드 커스텀

저장 단위는 `AssetId + Anchor + QuarterTurns`인 배치 레코드다. 예를 들어 `station.wall.l3`, 기준 칸 `(6,10)`, 회전 `1`이면 하나의 ㄴ자 설비를 복원할 수 있다. 칸마다 서로 다른 아이템으로 저장하지 않고 그룹당 한 레코드로 저장한다. `GroupId`는 편집 중 선택·전체 지우기용 식별자이며 에셋의 종류는 안정적인 `AssetId`로 식별한다.

향후 커스텀 UI는 정의의 `CompleteModel`로 배치 미리보기를 표시하고, 점유 좌표 전체의 경계·중복·이동 경로를 검사한 후 분할 프리팹을 생성하면 된다. 현재 제공한 것은 데이터·전체 외형·분할 메시·에디터 브러시다. 플레이어용 편집 UI와 저장 파일 로더는 이번 작업에 추가하지 않았다.

### 편집 방법

1. `Assets/ProjectFiles/Data/MechWorld/Fields`에서 전장을 고른다.
2. Inspector의 **Edit Terrain Tilemap**을 누른다. 전장별 팔레트와 **TurnZero Terrain Stamp** 브러시가 열린다.
3. Tile Palette의 Picker로 원하는 묶음의 셀을 고르거나 Brush Inspector의 `Stamp`에 같은 테마의 정의를 지정한다.
4. `Quarter Turns`의 0~3으로 회전하고 칠한다. 지우기는 묶음 전체를 평지로 되돌린다. 표준 GameObject Brush는 그룹을 이해하지 못하므로 묶음 작업에는 전용 브러시를 사용한다.
5. 프리팹을 저장한다. 큰 배경 오브젝트는 `Prefabs/Backdrops`에서 자유롭게 편집한다. 배경에는 입력·이동용 Collider를 추가하지 않는다.

생성 메뉴를 다시 실행하면 생성된 지형·팔레트·프리팹의 수동 편집을 덮어쓴다. 수동 맵은 별도 경로에 복제하고 생성 규칙 변경은 저작 코드에 반영한다.

## 렌더링과 수명

- 기존 `TurnZero/Readable Object` PBR 셰이더와 원본 메카의 노멀·금속/매끈함 맵을 유지한다. 메카의 매끈함 계수는 0.72, 인공적인 가장자리 발광은 0.08로 조정했다. 메카 재생성 도구도 같은 기본값을 사용한다.
- 새 표면은 Albedo, Normal, Surface의 3개 맵을 공유한다. Surface의 R=금속, G=AO, A=매끈함이다. Normal과 Surface는 선형 데이터로 임포트한다. 반사와 발광은 기존 관측 가독성 값에 맞춰 억제된다.
- `FieldEnvironmentProfile`이 테마별 주광·보조광, 삼색 환경광, 정적 반사 환경, 안개, ACES·색 보정·낮은 Bloom을 정의한다. 기존 PC 렌더러의 SSAO를 사용한다. 강한 피사계 심도나 모션 블러로 전장 정보를 가리지 않는다.
- `FieldEnvironmentLighting`이 전장 배경의 수명을 따라 설정을 적용한다. 기존 씬의 방향광과 RenderSettings를 보관하고 전장 교체/비활성화 시 복원한다. 정적 반사는 숨은 유닛의 현재 위치를 촬영하지 않는다.
- 원본 팩, 기체 애니메이션, 피해·사거리·이동·시야·설치 수치는 이 키트의 제작 대상이 아니다.

## 파일과 재생성

- Blender 소스: `Tools/Art/Sources/MechWorld/MechWorld.blend`, `AssetSource.json`
- 메시·텍스처·재질·게임 프리팹: `TurnZero/Assets/ProjectFiles/Art/MechWorld`
- 전장·48개 스탬프·4개 브러시·환경 프로필: `TurnZero/Assets/ProjectFiles/Data/MechWorld`
- 로컬 제작: `blender --background --factory-startup --python-exit-code 1 --python Tools/Art/Create-MechWorld.py`
- Unity 조립: **TurnZero > Mech World > Build all environments and props**
- 보유 파츠 갱신: **TurnZero > Mech World > Export owned kitbash parts for Blender**. `OwnedParts.json`에 정적 포즈의 메시·노멀·UV와 원본 프리팹 경로를 기록한다. 애니메이션 리그는 변경하지 않는다.
- 실제 Unity 렌더/썸네일 생성: `Tools/Checks/MechWorldPreview.cs`의 `CaptureAll`을 Unity CLI `script run`으로 실행. 조명 검수에는 `LocalLobby`에서 Play 모드 초기화가 끝난 뒤 실행한다. 테마별 `*-stamps.png`는 연결된 전체 외형이며, 상세·게임 이미지는 실제 분할 메시를 사용하는 전장이다. 비교 장면은 전용 레이어 30을 사용한다. 저장된 이미지에서 썸네일만 복원할 때는 `InstallThumbnails`를 사용한다.
- 실제 전장 검사: Play 모드에서 `Tools/Checks/MechWorldPlaycheck.cs`의 `Run`. 4개 테마를 차례로 초기화해 배치·600칸·조명·기지 클릭을 확인하고 게임 카메라 이미지를 저장한다. 검수 후 Play 모드를 종료한다.
- 비교 갤러리: 저장소 루트 `output/mech-world/index.html`
- 검사: EditMode의 `MechWorldContentTests`, 관련 기존 콘텐츠·메카·표현 검사. 실제 렌더와 검사 기록은 `output/mech-world`를 사용한다.

`.blend`, `.fbx`, `.png`는 실제 경로의 Git LFS 적용을 확인한다. `.meta`, 프리팹·재질·텍스트 메시 `.asset`, 생성 스크립트와 출처 기록은 일반 Git으로 관리한다. 플레이어 빌드·목표 PC의 GPU 시간은 별도 측정 항목이며 에디터 프리뷰로 대체하지 않는다.

## 디테일 보강판 검수 기록

- 관련 EditMode 14개·PlayMode 24개, 총 38개가 통과했다. 연결형 모델의 재구성·내부 평지 틈·안정적인 ID·브러시 묶음의 기준 칸까지 검사한다. 최종 결과는 `refinement-*-tests*.json`에 보관했다.
- 실제 Play 모드에서 4개 테마의 600칸·메카 10기 배치·Planning 진입·환경 반사·후처리·새 기지 클릭 판정을 확인했다. 로비에는 기존 5개와 새 4개가 함께 표시된다.
- 모델·텍스처·Blender 원본·썸네일·개선 전후 검수 이미지 총 273개 실제 바이너리 경로의 `filter: lfs`를 확인했다. 스테이징·커밋은 수행하지 않았으므로 스테이징된 LFS 포인터 검사는 미실행이다.
- 새 키트의 누락 `.meta`·중복 GUID는 없으며 컴파일과 최종 콘솔 오류는 0개다. `git diff --check`와 `graphify update .`를 수행했다.
- 검수 종료 상태는 변경 없는 `LocalLobby`, Play 정지, Run In Background 꺼짐이다. 검수 전 사용자 변경과 폰트 스냅샷을 보존했다.
- 세부 결과: `output/mech-world/verification.json`. 실제 PC 플레이어 빌드·GPU 시간·장시간 메모리는 미측정이다.

## 디테일 보강과 재사용 내역

이번 보강은 보유 메시와 원본 맵을 실제로 사용한 키트배시다. Mech Constructor LtMed·Spiders의 모터·프레임·연료통·조종실·장갑·화물함·제트팩·안테나, Polygon Sci-Fi City의 배관·발전 설비·환기구·잔해, Cyberpunk City의 대형 환기 설비를 Blender로 가져왔다. `OwnedParts.json`은 13개 원본 프리팹의 경로·정적 포즈 메시·노멀·UV를 기록한다. 메시 방향과 인덱스는 `Tools/Art/Verify-OwnedParts.py`로 검사한다.

Blender에서는 이 파츠를 재배치하고 새 받침·장갑 몸체·셔터·굽은 배관·침식 지형·뿌리·양치식물을 만들었다. 가공한 모서리에는 면적 기반 노멀을 적용하고 원본 메카 파츠의 UV는 재투영하지 않는다. 연결형 모델을 만든 뒤 칸별로 잘라내므로 긴 몸체와 배관이 내부 칸 경계에서 이어진다. `.blend`의 이미지 경로는 저장소 내 상대 경로로 보관한다.

Unity에서는 Cyberpunk City의 `SM_MERGED_BP_Building9`, `SM_House_Shop_A_Front`, `SM_Vent_Round_F`, `SM_Pipe_Wall_Side_A`를 외곽 18곳에 직접 재사용한다. 기존 프로젝트용 URP 재질을 연결하고 Collider·원본 제어 스크립트·라이트·반사 프로브가 게임 입력이나 숨은 정보에 영향을 주지 않게 정리한다. `M_Steel_03`·`M_Concrete_02`의 기존 타일형 노멀도 새 금속·암석 표면에 공유한다. 이 직접 배치·재질 재사용은 Blender 메시 재사용 수량과 별도로 집계한다.

Blender 쪽 실제 조합 횟수는 `Manifest.json`의 `Reuse.Placements`에, 모델별 원본 파츠는 `Models[].OwnedParts`에 기록한다. 삼각형 비중을 작업 시간이나 창작 기여도의 비율로 환산하지 않는다. 개선 전·후와 대형 구조물의 실제 Unity 렌더는 `output/mech-world/index.html`에서 비교한다.

## 도시 대표 구역 시인성 보강

1차 고정 카메라 비교는 `output/urban-readability/index.html`, 변경과 검수 조건은 같은 폴더의 `Report.md`에 보관한다. 도시 조명·아스팔트 재질을 보강하고 공유 시야 표현·필드 경계·월드 체력바와 기지 라벨을 정리했다. 1차 단계에서는 기존 메시·텍스처·반사 큐브맵을 사용했다.

재생성 메뉴는 **TurnZero > Mech World > Apply Urban readability**다. `LocalBattleReadabilityAuthoring.ApplyUrban`이 도시 프로필·재질·배경과 세션 프리팹을 갱신한다. 전체 전장 재생성에도 도시 재질·프로필 설정과 경계·기지 라벨 스타일이 유지된다.

`LocalTileView`는 미탐색 지형 오브젝트를 꺼 충돌체·자식 광원까지 숨기고 공통 바닥을 사용한다. `ReadableObject.shader`의 `_Observation`은 현재 시야 1, 마지막 관측 0.5, 미탐색 0이다. 기억 표현은 현재 광원·그림자·반사·피격 플래시와 독립적이다. 숨은 상태의 실제 정보를 새로 읽어 표시하지 않는다.

`Tools/Checks/UrbanReadabilityPreview.cs`의 `CaptureAfter`는 보관한 개선 전 상태와 카메라·관측 셀·유닛 배치를 비교한다. `CaptureBefore`는 기존 기준을 덮어쓰지 않는다. `VerifyHiddenState`는 실제 미탐색 지형과 숨은 적 상태를 바꾼 두 렌더 이미지의 일치를 검사한다.

## 도시 자유 형상과 연속 시야

최신 비교는 [도시 형상·시야 갤러리](../output/organic-urban/index.html), 제작 범위와 검수 근거는 [검수 내역](../output/organic-urban/Report.md)에 기록한다. 도시 장애물·벽과 공통 기지·소품의 Blender 원본 15종을 다시 만들었으며, 대형 설비 6종에서 시야 처리용 조각 20개를 파생했다. 기존 전체 라이브러리는 72종이며 이번 작업에서 다른 테마의 지형을 모두 재제작한 것은 아니다.

사각 받침과 칸별 벽체 대신 둥근 압력 용기, 열교환기, 곡선 배관, 열린 갠트리를 사용한다. 2칸·ㄴ자 3칸·십자 5칸 설비는 하나의 전체 모델을 만든 뒤 칸별 공개를 위해 잘라낸다. 이번 15종에는 보유 파츠 8종을 68회 배치했고 기존 PBR 맵을 재사용했다. Blender 원본은 `Tools/Art/Sources/MechWorld/UrbanIndustrial.blend`, 생성 명령과 대상 목록은 같은 폴더의 `UrbanIndustrialSource.json`에 있다. 추가 구매·외부 AI 생성·새 패키지 설치는 없다.

재생성은 저장소 루트에서 다음 명령을 실행하고, Unity에서 **TurnZero > Mech World > Rebuild Urban industrial models** 메뉴를 사용한다. `RebuildUrbanModels`는 도시 프리팹·연결형 스탬프·공통 소품·재질을 갱신하며 저장된 필드 배치를 다시 칠하지 않는다.

```powershell
blender --background --factory-startup --python-exit-code 1 --python Tools/Art/Create-MechWorld.py -- --urban-industrial
```

도시 `FieldAppearance.ContinuousGround`는 칸별 바닥 외형을 이음새 없는 평면으로 바꾼다. 아스팔트는 월드 좌표 텍스처를 사용해 회전·교대 색상에 따른 격자가 드러나지 않는다. 이동·설치·선택·시야 차단 규칙과 충돌체는 기존 격자를 유지한다.

`LocalFieldFogView`는 현재 관측·탐색 이력으로 보간과 블러를 거친 표현용 마스크를 만들고, `LocalTileView`가 렌더러별 `MaterialPropertyBlock`으로 전달한다. `FieldFog.hlsl`은 현재 시야·기억·미탐색의 명암을 자연스럽게 연결한다. 실제 적 공개, 미탐색 지형 비활성화, 파티클 차단에는 기존 엄격한 관측 판정을 사용한다. 부드러운 지형 경계가 적 공개 범위를 넓히지 않는다.

`CaptureOrganicBefore`와 `CaptureOrganicAfter`는 같은 카메라·배치·현재 시야 35칸·탐색 이력 360칸을 비교한다. `VerifyOrganicHiddenState`는 숨은 지형 11조각·적 5기·적 기지 체력을 바꾼 두 프레임의 일치를 확인한다. 현재 검수는 Unity 에디터 기준이며 독립 PC 빌드의 프레임 시간·GPU 메모리·장시간 실행은 별도 측정이 필요하다.

## 격자와 시야 판독 보강

최신 화면은 [격자·시야 비교](../output/grid-visibility/index.html)에 보관한다. 곡선 시야와 연속 바닥 위에 실제 타일 격자를 추가했다. 현재 시야 셀은 연속선·작은 중앙 십자, 비시야 셀은 어두운 점선으로 구분한다. 시야 블러 폭을 줄여 타일 중심은 실제 판정과 분명하게 일치하도록 했다. 격자 대비는 곡선 명암 경계와 선택·사거리 표시를 가리지 않도록 낮췄다.

`CaptureGridBefore`·`CaptureGridAfter`는 동일한 카메라·배치·시야를 검증한다. `InspectGridReadability`는 실제 600칸의 격자 상태와 시야 마스크 중심을 검사하고 확대·축소 화면을 촬영한다. `VerifyGridHiddenState`는 숨은 지형·적 상태를 바꾼 렌더의 일치를 검사한다. 구현·수정 위치는 [전장 표시 문서](FieldIndicators.md), 실제 검사 결과는 [검수 내역](../output/grid-visibility/Report.md)에 있다.

## 곡선 시야에 이어지는 격자

최신 화면은 [곡선 시야·연속 격자 비교](../output/grid-contour/index.html)에 보관한다. 이전 격자의 중앙 십자와 타일별 밝기·연속선/점선 전환을 제거했다. 같은 얇은 격자에 바닥과 동일한 연속 시야 값을 적용해 밝은 셀 테두리가 계단형 외곽을 만들지 않도록 했다. 타일 중심의 명암은 실제 시야 판정과 일치하는지 검사한다.

`CaptureContourBefore`·`CaptureContourAfter`가 같은 카메라와 시야를 비교하고, `InspectContourReadability`가 600칸의 판정·확대·축소 화면을 검사한다. `VerifyContourGridContinuity`는 바닥의 이진 관측 속성을 뒤집어도 렌더가 바뀌지 않는지 확인하며 `VerifyContourHiddenState`는 숨은 상태의 렌더 일치를 검사한다. [변경·검수 내역](../output/grid-contour/Report.md)에 수치와 원본 JSON을 기록한다.
