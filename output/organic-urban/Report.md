# 도시 형상·연속 시야 개선 검수

[전후 비교 갤러리](index.html)는 실제 Unity 6000.3.5f2 / URP 17.3.0 에디터 렌더를 사용한다. 도시 형상과 공통 기지·소품을 우선 개선했으며, 시야 표현은 공유 필드 렌더링에 적용했다. 다른 테마 지형의 전면 재제작은 이번 범위에 포함하지 않는다.

## 모델과 재질

사각 받침과 직각 벽체를 둥근 압력 용기, 열교환기, 열린 갠트리, 곡선 배관으로 교체했다. 다단 베벨·연속 노멀과 플랜지·볼트·밸브·상부 프레임·양쪽 기계 부품을 추가했다. 금속 장갑 표면의 광택을 낮추고 기존 PBR 맵을 재사용했다. 공통 Armor 재질 보정은 해당 재질을 사용하는 다른 설비에도 반영된다.

| 항목 | 실제 제작 내역 |
|---|---|
| 다시 만든 원본 | 15종: 도시 단일 셀 4종, 연결형 설비 6종, 공통 기지·소품 5종 |
| 파생 메시 | 연결형 설비 6종을 시야 처리용 20조각으로 분할 |
| 교체한 FBX | 원본 15개 + 파생 20개 = 35개. 기존 GUID 유지 |
| 보유 메시 재사용 | 이번 15종에 파츠 8종을 68회 배치 |
| 원본 삼각형 합계 | 578,958개. 15종 원본 합계이며 파생 조각은 중복 집계하지 않음 |
| 전체 기존 라이브러리 | 원본 72종. 이번 재제작 15종은 그 일부 |
| 새 구매·외부 AI·패키지 설치 | 없음 |

보유 Cyberpunk City·Mech Constructor 파츠의 UV와 재질 연결을 유지했다. 기존 albedo·PBR 텍스처를 사용하며 이번 단계에서 새 텍스처 이미지를 생성하지 않았다. 재사용 수량은 [모델 집계](model-statistics.json), 모델별 출처는 `Assets/ProjectFiles/Art/MechWorld/Manifest.json`의 `Models[].OwnedParts`에서 확인한다. 이 수량을 작업 시간이나 창작 기여도 비율로 환산하지 않는다.

2칸·ㄴ자 3칸·십자 5칸 설비는 하나의 연결된 몸체와 배관을 먼저 모델링한 뒤 시야용 조각으로 잘랐다. 칸마다 같은 상자를 이어 붙이지 않는다. 게임 판정과 플레이어 필드 편집은 기존 격자·스탬프를 유지한다. 도시 바닥은 이음새 없는 평면과 월드 좌표 텍스처를 사용하며, 필요한 전술 표시만 격자 위에 나타난다.

## 시야와 비공개 정보

`LocalFieldFogView`는 현재 관측·탐색 이력만으로 표현용 마스크를 만든다. 셀당 8샘플, 패딩 2셀, 분리형 박스 블러 3회와 bilinear 보간을 사용한다. 고정된 월드 좌표 변화로 경계의 규칙성을 줄이고 현재 시야·기억·미탐색의 명암을 이어 준다. 시야가 변하지 않으면 마스크를 다시 만들지 않는다. 마스크는 필드가 소유하며 종료·크기 변경 시 해제한다.

부드러운 표현은 지형의 명암에 적용한다. 적 공개·마지막 관측 처리·미탐색 지형 오브젝트와 자식 광원·충돌체 비활성화·파티클 마스킹은 기존의 엄격한 관측 판정을 유지한다. 경계의 흐림이 적 공개 반경을 확장하지 않는다. 이동·공격·설치·시야 차단 계산은 바꾸지 않았다.

[숨은 상태 검사](privacy-check.json)는 미탐색 지형 11조각, 숨은 적 5기, 적 기지 체력을 바꿔 두 프레임을 비교했다. 두 이미지의 SHA-256은 모두 `F50548BCF8D2D0BCC20285C118342273D4FFECD40EB240575BCDD3AE19113187`로 일치했다. 이는 검사한 상태에서의 결과이며 모든 미래 콘텐츠에 대한 일반적인 증명은 아니다.

## 비교와 자동 검사

실제 전장 전후 캡처는 해상도 1600×1000, 동일한 카메라 위치·회전·투영·클리핑·유닛 배치, 현재 시야 35칸·탐색 이력 360칸을 사용했다. [개선 전 상태](before-state.txt)와 [개선 후 상태](after-state.txt)가 일치하며 [캡처 결과](after-capture.json)의 `MatchedBaseline`은 true다. 비교용 정찰 이력은 고정했고 전체 공개 모드는 사용하지 않았다. 연결형 설비·소품 탭은 같은 검수 스테이지에서 촬영한 외형 비교다.

| 자동 검사 | 통과 |
|---|---:|
| FieldFogTests | 4 |
| UrbanReadabilityTests | 3 |
| MechWorldContentTests | 6 |
| BattlefieldReadabilityTests | 8 |
| PresentationComponentTests | 2 |
| LocalContentTests | 6 |
| BattlePresentationTests | 20 |
| MechPresentationTests | 5 |
| 숨은 공격자의 투사체·피격 공개 검사 | 1 |
| 합계 | 55 |

검사는 마스크 연속성·리소스 해제·원래 시야 상태 유지, 바닥 경계와 충돌체, 대형 설비의 조각 재구성·배치, 게임 중 적 표시·체력바·가동 광원·이펙트를 확인한다. 상세 원본 JSON은 이 폴더에, 최종 집계와 LFS·메타데이터 확인은 [verification.json](verification.json)에 저장한다.

최종 컴파일·두 셰이더 오류는 없으며 콘솔 오류도 0건이다. 남은 경고 1건은 재생 정지 명령의 `Editor is already in edit mode` 안내로 확인했다. 에디터는 변경 없는 LocalLobby·재생 정지·백그라운드 실행 해제 상태로 복원했고, QA 글리프 캐시 외 기존 글꼴 변경은 작업 시작본과 해시가 일치한다. `graphify update .`도 완료했다.

## 원본과 재생성

- Blender 편집 원본: [UrbanIndustrial.blend](../../Tools/Art/Sources/MechWorld/UrbanIndustrial.blend)
- 대상·명령: [UrbanIndustrialSource.json](../../Tools/Art/Sources/MechWorld/UrbanIndustrialSource.json)
- 모델 제작: `Tools/Art/MechWorldIndustrial.py`, 공통 내보내기: `Tools/Art/Create-MechWorld.py`
- Unity 연결: `MechWorldFieldAuthoring.RebuildUrbanModels()`
- 캡처: `Tools/Checks/UrbanReadabilityPreview.cs`의 `CaptureOrganicBefore`, `CaptureOrganicAfter`, `VerifyOrganicHiddenState`
- 원본 비교: `Tools/Checks/MechWorldPreview.cs`의 `CaptureOrganicStamps`, `CaptureOrganicProps`

```powershell
blender --background --factory-startup --python-exit-code 1 --python Tools/Art/Create-MechWorld.py -- --urban-industrial
```

이후 Unity 메뉴 **TurnZero > Mech World > Rebuild Urban industrial models**를 실행한다. 기존 필드 배치를 다시 칠하지 않고 도시 모델·스탬프·공통 소품·재질을 갱신한다. 기존 `MechWorld.blend`와 다른 테마 원본은 보존한다.

## 검수 범위

PC 우선 에디터 기준으로 컴파일·셰이더·자동 검사·실제 렌더를 확인했다. 독립 PC 빌드의 GPU 프레임 시간, GPU 메모리, 장시간 실행은 측정하지 않았다. 위 삼각형 수는 라이브러리 원본 통계이며 실제 한 화면의 렌더 비용이나 목표 FPS를 의미하지 않는다. 새 LOD 제작은 이번 작업에 포함하지 않았다.

새 바이너리는 실제 경로별 LFS 속성을 확인한다. 코드·메타·프리팹·재질·텍스트 메시 에셋은 일반 Git을 유지한다. 이 작업에서는 스테이징이나 커밋을 하지 않았으므로 커밋 직전의 LFS 포인터 검증은 아직 수행하지 않았다.
