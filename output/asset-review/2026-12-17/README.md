# 전장 에셋 비교와 릴레이 공장

2026-12-17. 로컬에 임포트된 에셋과 현재 게임의 실제 사용 구성을 비교했다. **Synty Polygon Sci-Fi City를 전장 기본 팩으로 선택**하고 Mech Constructor 유닛과 Synty Particle FX는 유지한다. CyberpunkCity는 기존 도시 맵으로 보존한다. 기능이 부족할 때만 개별 소품의 크기·재질·밀도를 맞춰 혼합한다. [판단 근거](../../../Project/AssetSelection.md).

## 실제 결과

로비 다섯 번째 **릴레이 공장 / Relay Foundry**를 선택한다. 기존 네 맵과 기본 선택은 그대로다.

![실제 로비](lobby.png)

아래는 기존 카메라·시야·HUD를 사용하는 실제 계획 화면이다.

![정상 플레이 화면](battle.png)

아래 전체 화면은 배치 검토를 위해 **런타임에서만 시야를 공개하고 HUD를 숨긴 임시 카메라**로 촬영했다. 제품의 카메라·시야 규칙은 바꾸지 않았다. 필드 주변에 같은 산업 시설의 서비스 데크·창고·적재 구역·관로·발전 설비를 연결했다.

![맵 전체 검토](overview.png)

기지·아이템·관측기·포탈 입구·출구의 실제 게임 프리팹이다. 장치만 런타임 검토 무대에 배치했다. 포탈의 꺾쇠는 입구는 중심으로, 출구는 바깥으로 향한다.

![기지와 장치 모델](models.png)

AI가 생성한 시안이나 합성 화면이 아닌 Unity Game View 캡처다.

## 편집

1. `Assets/ProjectFiles/Data/Fields/Field-RelayFoundry.asset`을 선택한다.
2. Inspector의 **Edit Terrain Tilemap**을 누른다.
3. 전용 **FoundryPalette**의 Ground tile·Wall tile·Cover tile을 GameObject Brush로 칠하거나 지운다.

600개의 3D 프리팹이 있는 XZ Tilemap, 3×3 간격을 사용한다. 벽 44·낮은 엄폐 20, 일반 지형 536개는 연결된다. 기본 배치 기지 사이 최단 경로는 13칸이며 세 갈래 접근과 측면 우회를 제공한다. [BFS](level-metrics.json), [실제 편집기 연결](brush-editor.json).

생성 원본은 `RelayFoundryAuthoring`·`RelayFoundryModels`·`RelayFoundryBackdrop`이다. **TurnZero → Local Playtest → Create Relay Foundry field**는 생성물의 GUID를 유지하며 갱신한다. 수동 지형/모델 수정을 남기려면 생성물을 별도 복제하거나 저작 코드를 수정한다. 아트는 `Assets/ProjectFiles/Art/RelayFoundry`에 있다.

## 측정값과 해석

| 항목 | Synty Sci-Fi City | CyberpunkCity |
|---|---:|---:|
| 원본 폴더, meta·설치 패키지 제외 | 75.2MiB | 2,288.4MiB |
| FBX / 프리팹 | 608 / 632 | 283 / 331 |
| 재질 / 텍스처 파일 | 58 / 52 | 273 / 172 |

Cyberpunk에는 별도로 약 2.15GiB URP 설치용 unitypackage가 있다. 데모·변형·미사용 파일까지 포함한 저장 공간이며 실행 빌드 크기가 아니다. [인벤토리 원본](inventory.json).

| 현재 배경 | 활성 LOD0 삼각형 | 재질 슬롯 | 참조 텍스처 Editor 메모리 |
|---|---:|---:|---:|
| Cyberpunk Depot | 1,260,630 | 38 | 224.2MiB |
| Courtyard | 41,018 | 124 | 170.9MiB |
| Moss garden | 38,634 | 84 | 53.4MiB |
| Slate keep | 35,602 | 96 | 53.4MiB |
| Relay Foundry | 50,016 | 2 | 5.4MiB |

`Tools/Checks/AssetSuitabilityAudit.cs`에서 활성 계층·렌더러의 LOD0만 합산했다. TMP는 제외하며 동일 메시가 여러 번 배치되면 각 배치 비용으로 센다. 텍스처는 배경 재질의 참조를 중복 제거해 `Profiler.GetRuntimeMemorySizeLong`으로 측정했다. VRAM, 전체 경기 메모리, 압축 빌드 용량을 뜻하지 않는다. 슬롯 수는 전체 프레임 Draw Call과 다르다. [최종 원본과 소형 모델 표본](asset-audit-final.json).

Cyberpunk의 값은 현재 대형 합체 건물 반복 배치의 영향이 크다. Synty도 기존 맵처럼 작은 모델을 나누어 놓으면 슬롯 수가 많다. 새 맵은 배경을 두 재질 그룹으로 병합하고 2K 색상 아틀라스 하나를 공유한다. 단순히 low-poly라는 이유만으로 저비용이라고 판단하지 않는다. [참고 Game View 프레임](foundry-frame.json)은 유닛·지형·UI·그림자를 포함한 Editor 스냅샷이며 FPS나 기기 성능 비교가 아니다.

## 검증

- 전체 EditMode **171/171**: [결과](editmode.json).
- 로비 전환 PlayMode **5/5**: [결과](scene-flow-tests.json).
- 최종 아트 갱신 뒤 새 맵 검사 **3/3**: [결과](foundry-tests-final.json). 브러시 교체/지우기, 프리팹/셀 좌표/지형 판정, 연결·대칭·배치, 모델 크기·의존성·충돌체·유효 메시·신호 병합을 확인했다.
- 실제 로비·정상 게임·전체 배경·장치 촬영, 팔레트 열기와 기존 네 맵 보존을 확인했다.
- [최종 편집기 상태](final-state.json), [최종 콘솔](final-console.json).

첫 전체 검사에서 외부 오디오 데모까지 제품 UI 규칙을 적용하던 검사 범위와 프리팹의 layoutGrid 조회 가정을 수정한 후 전체 재검사를 통과했다. 평면 원본의 높이가 0인 합성 과정도 보정하고 비유한 좌표 검사를 추가했다. 원본 외부 에셋은 수정하지 않았다.

최초 팔레트 미리보기의 Editor GUI finite assertion은 메시와 셀 좌표 확인 후 팔레트를 닫아 새로 여는 경로에서 재발하지 않았다. [최초 기록](palette-initial-console.json), [재확인 오류 0](palette-final-console.json). 종료 시 LocalLobby 비변경·Play 정지·1600×900·컴파일/콘솔 오류 0으로 복원했다. 코드 그래프도 3729 nodes / 8092 edges로 갱신했다.

모바일 실기기·GPU 시간·실행 파일 빌드·전체 PlayMode 묶음은 이번 범위에서 검사하지 않았다. 현재 설정이 다섯 맵을 모두 참조하므로 Cyberpunk 리소스는 빌드에서 자동 제외되지 않는다. 출시 맵과 로딩 경계를 정한 뒤 별도 프로파일링이 필요하다. 커밋은 만들지 않았다.
