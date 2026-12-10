# Cyberpunk Depot 비교 — 2026-12-09

아래 이미지는 첫 비교 버전이다. 현재 구현은 [연결형 도시 장애물·램프형 관측기](connected/README.md)와 [최신 지휘 기지·포털 방향·보급 상자](revision-2/README.md)에 반영되어 있다.

HIVEMIND CyberpunkCity의 메시·텍스처로 만든 별도 맵이다. 기존 3개 맵은 보존했다. 로비에서 **CYBERPUNK DEPOT**를 골라 시작한다.
![실제 게임 비교](comparison.png)

![생성 모델](models-contact.png)


- `original.png` / `cyberpunk.png`: 같은 게임 카메라 설정과 같은 공개 표시용 배치의 원본/신규 맵. 실제 Unity 렌더이며 AI 시안이 아니다.
- `cyberpunk-overview.png`: 외곽 건물을 보기 위해 검토용 설정 사본에서만 줌 제한을 넓힌 전체 조망. 제품의 줌 제한은 바꾸지 않는다.
- `models/`: 실제 생성 프리팹의 에디터 미리보기. 인게임과 달리 일정한 촬영용 조명을 사용한다.

`Tools/Checks/CyberpunkComparisonPreview.cs`는 LocalBattle Play mode의 준비 단계에서 공개 뷰의 위치·아이템·설치물을 일시적으로 배치한다. 맵별로 설정 사본을 초기화한 뒤 이 스크립트를 실행하고 Unity capture_game_view(source=screen)로 촬영했다. 원본 경기·씬·설정에는 저장하지 않는다. `CyberpunkModelPreview.cs`는 프리팹 미리보기를 만든다.

URP 패키지의 자료 중 재질/그래프만 새 GUID로 분리해 원본 메시·텍스처를 재사용했다. 실제 게임용 재질은 URP PBR와 관측 처리를 지원한다. 모델 출처와 구성은 [WorldAssets.md](../../../Project/WorldAssets.md#cyberpunk-depot--2026-12-09), 검사 결과는 [Verification.md](../../../Project/Verification.md#42-2026-12-09-cyberpunk-비교-전장)에 둔다.

캐릭터는 Mech Constructor, 전투 VFX는 Synty를 유지한다. 추가된 맵·기지·설치물·아이템의 모델은 CyberpunkCity만 사용한다. 모바일 실기기·최대 오브젝트/입자 중첩 성능은 미측정이다.
