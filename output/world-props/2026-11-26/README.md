# 월드 소품과 전장 외곽 — 2026-11-26

Unity 6000.3.5f2에서 프로젝트의 실제 프리팹과 URP 머티리얼로 렌더링했다. AI 생성 시안이 아니다. 사용한 원본과 재생성 메뉴는 [WorldAssets.md](../../../Project/WorldAssets.md)를 따른다.

## 소품 비교

왼쪽부터 제작 재료 보급 상자, 포탈 입구, 포탈 출구, 시야 관측기, 기지 지휘 코어다. 비교 이미지의 포탈 색은 입출구를 보기 쉽게 구분한 예시이며 경기에서는 소유 팀 색을 따른다.

![소품 비교](devices.png)

## 전장 외곽

맵 비교 렌더에서는 모든 타일을 현재 시야 상태로 표시했다. 실제 경기의 시야와 가동 상태는 공개된 BattleView를 사용한다.

| 맵 | 전체 | 확대 |
|---|---|---|
| Courtyard — 정비 구역 | [전체](courtyard-overview.png) | [정비 차체·화물](courtyard-detail.png) |
| Moss Garden — 발전 구역 | [전체](moss-garden-overview.png) | [발전 설비·배관](moss-garden-detail.png) |
| Slate Keep — 검문 구역 | [전체](slate-keep-overview.png) | [차단 장비·통신](slate-keep-detail.png) |

외곽 장식은 논리 필드 밖의 비충돌 모델이다. 게임의 타일 수·지형 좌표·이동·시야·공격 규칙과 구분한다.

## 실제 인게임 화면

로비의 빠른 시작으로 진입한 경기의 준비 단계다. 네 소품은 표시 점검을 위해 임시 관측 뷰에 배치했다. DEBUG VISION 상태이며 실제 건설 비용·가동 검사는 별도 PlayMode 검사에서 확인했다. 이 배치는 게임 데이터에 저장하지 않았다.

![인게임 표시 확인](gameplay.png)
