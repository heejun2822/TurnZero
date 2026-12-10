# 기본 맵 변경 — 2026-12-10

현재 순서는 **Cyberpunk Depot → Courtyard → Moss garden → Slate keep**다. LocalMatchSetup의 기본 MapIndex 0으로 Cyberpunk Depot를 선택하며 로비 버튼도 같은 순서다.

`CyberpunkCityAuthoring.UseAsDefault`는 기존 맵 상대 순서를 보존해 첫 맵을 설정하고 로비 라벨을 갱신한다. 모델 재생성 때도 적용한다. Courtyard 원본을 에셋 경로로 찾고 기존 맵 장식과 표현 검사에서 고정된 배열 위치 의존을 제거했다.

- [전체 EditMode 151/151](editmode.json)
- [전체 PlayMode 첫 실행 87/88](playmode.json): 검사 중 지원되지 않는 에디터 진단 호출이 남긴 콘솔 오류로 로비 검사 1개가 실패했다.
- [영향받은 로비 클래스 독립 재검사 5/5](lobby-playmode.json)
- [새 로비 MapIndex 0·첫 선택 라벨·전체 순서](lobby-default.json)
- [기본 빠른 시작 MapIndex 0·Cyberpunk Depot·600타일·LayoutError 없음](battle-default.json)

선택 순서와 관련 저작/검사 코드만 조정했다. 모델·지형·전투 규칙은 유지하며 종료 후 로비 비변경·Play mode 종료 상태로 복원했다.
