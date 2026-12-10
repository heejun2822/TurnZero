# Synty 전투 이펙트 적용 확인 — 2026-12-05

실제 임포트한 Synty Particle FX와 현재 게임 모델을 Unity에서 렌더링한 이미지다. AI 생성 시안이 아니다.

- [게임 프리셋 미리보기](effect-contact-sheet.png): 왼쪽부터 Vanguard·Shade·Pyre·Binder·Deadeye. 위에서 이동/모델, 일반 공격의 투사체와 착탄, 스킬, 공통 상태 효과 순서다. 정지 상태의 궤적은 검토용으로 넣었으며 해당 행의 한 장면이 실제 공격 타이밍 전체를 뜻하지 않는다.
- [게임 씬 상태 효과](in-game-state-effects.png): 플레이 모드의 표시용 뷰에 포털 입출구·관측기·불타는 지대·은신·고정 대기를 넣어 타일, 모델, HP와의 관계를 확인했다. 디버그 시야와 검토용 카메라를 사용한 화면이며 원본 설정·경기 판정·저장 씬을 바꾸지 않았다. 검토 후 플레이를 종료하고 원래 로비 씬으로 복귀했다.

원본 프리팹, 발생 대상/상황, 표현, 반복 수명과 정보 표시 유지 항목은 [WorldAssets.md](../../../Project/WorldAssets.md#synty-전투-이펙트--2026-12-05)를 따른다. 라이브러리는 `TurnZero/Assets/ProjectFiles/Data/BattleEffects.asset`, 게임 프리셋은 `Prefabs/Effects`, 재질은 `Art/Materials/Effects`다.

## 실행 증거

| 검사 | 결과 |
|---|---|
| 코어 | `dotnet run --project Tools/Checks/TurnZero.Checks.csproj -c Release` — 106/106 |
| 전체 EditMode | [144/144](../../../Tools/Checks/Results/20261205-particle-all-editmode.xml) |
| 전체 PlayMode | [80/80](../../../Tools/Checks/Results/20261205-particle-all-playmode.xml) |
| 최종 프리셋·잔광 재질 | [2/2](../../../Tools/Checks/Results/20261205-particle-assets-final.xml) |
| 최종 재생·상태·공개·정리 | [7/7](../../../Tools/Checks/Results/20261205-particle-focused-final.xml) |

Unity 6000.3.5f2 / URP 17.3.0 / Windows Editor에서 확인했다. CLI의 `self-update`는 실행 당시 최신 1.3.0을 설치했다. 기존 편집기를 닫고 새 인스턴스를 여는 CLI 테스트 대신 현재 편집기의 TestRunner API를 사용했다. 연동 서버 연결 종료 후에는 최신 CLI의 새 MCP 연결로 검토 플레이 종료와 로비 복귀를 확인했다.

모바일 실기기 성능, 최대 수의 중첩 지대·포털, 색각 접근성과 최종 사운드 조합은 측정하지 않았다. 고밀도 전장에서는 프리셋의 크기·방출량·수명과 카메라 거리별 가독성을 추가 조정할 수 있다.
