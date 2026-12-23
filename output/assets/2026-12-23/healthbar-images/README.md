# 고정 체력 프레임과 HP/피해 Image

2026-12-23 / DEC-187 / R-UI-06·23 / TC-189.

체력바의 배경과 눈금은 고정하고, 프리팹에 미리 연결한 HP Image와 앰버 피해 Image의 RectTransform 시작/끝 비율만 갱신한다. 로스터의 캐릭터·기지는 연속형, 전장·선택 상세는 동일한 간격의 눈금을 유지한다. 최대 HP나 바 크기가 바뀔 때만 눈금을 다시 만든다.

## 실제 화면

합성 없이 Unity GameView를 ScreenCapture로 촬영했다. 가로는 1600×900, 세로는 900×1600이다.

- [공격 전](battle-ko.png): #1 HP 14/14.
- [실제 피격 순간](damage-ko.png): #1 HP 11/14, 앰버 피해 3. 로스터는 연속형이며 상세·전장은 눈금이 유지된다.
- [페이즈 종료 후](phase-ended-ko.png): HP 11/14를 유지하고 앰버만 사라진다.
- [세로 화면](portrait-ko.png): 같은 체력 정보와 연속/눈금 구분을 유지한다.

촬영은 저장하지 않는 런타임 설정 사본을 사용했다. 적 #1을 아군 #1의 두 타일 앞에 배치한 뒤 P2의 실제 공격을 예약하고 정상 전투 판정·재생을 실행했다. [재현 스크립트](capture-damage.cs)는 Assets 밖의 검수 자료이며 게임에 포함되지 않는다. 원본 설정·씬·전투 규칙은 변경하지 않았다. 촬영 후 임시 설정을 정리하고 Play를 종료했다.

## 실측

| 시점 | HP | 페이즈 손실 | HP Image 구간 | 피해 Image 구간 | 피해 표시 |
|---|---:|---:|---|---|---|
| 공격 전 | 14 | 0 | 0~1 | 1~1 | 숨김 |
| 피격 | 11 | 3 | 0~0.785714 | 0.785714~1 | 표시 |
| 페이즈 종료 | 11 | 0 | 0~0.785714 | 0.785714~0.785714 | 숨김 |

[공격 전](before.json), [피격](damage.json), [종료 후](phase-ended.json)의 Image 인스턴스 ID 네 개가 동일하다. 전장 프레임 폭 216, 상세 프레임 폭 149.722519가 유지됐으며 두 눈금의 dirty callback은 전 구간 **0회**였다. 프리팹에 있는 피해 Image 수도 **35개**로 일정했다. 이는 해당 조건에서 눈금 메시를 재생성하지 않았다는 검증이며 FPS·GPU 비용을 측정한 결과는 아니다.

## 검증

| 검사 | 결과 |
|---|---|
| [전체 EditMode](editmode.json) | **178/178**. 35개 바의 사전 연결·Image 분리·레이캐스트 차단·눈금 계층/활성화와 기존 회귀 |
| [인게임 PlayMode](smoke-tests.json) | **32/32**. 전체/부분/0/미관측 HP, 연속 바·앰버 비율/해제, 가로/세로·기존 조작 회귀 |
| [전장 표현 PlayMode](presentation-tests.json) | **19/19**. HP·피해 변화 중 고정 눈금, 최대 HP 변경 시 재생성, 균일 간격·기존 전장 회귀 |
| [단일 고정 프레임 검사](frame-test.json) | **1/1**, 위 19개에 포함하므로 중복 합산하지 않음 |
| [컴파일](compile.json) | 오류 0. 기존 파티클 저작·외부 Imphenzia의 사용 중단 API 경고 9건 |
| [최종 에디터](final-state.json)·[씬](final-scene.json)·[콘솔](final-console.json) | LocalLobby 비변경·한국어·Play 정지·RunInBackground false. 현재 콘솔 오류/경고 0 |

폰트 3개와 CSV 3개의 파일 바이트는 작업 시작 사본과 일치하도록 복원해 기존 미커밋 변경을 보존했다. 폰트는 다시 임포트했다. 실제 촬영 PNG 네 개는 `git check-attr filter -- <실제 경로>`로 LFS 적용을 확인했고 C#·메타·프리팹은 일반 Git이다. 스테이징·커밋하지 않았다.

## 구현과 원본

- `LocalHealthBarView`: HP Image는 0~현재 HP, 피해 Image는 현재 HP~현재 HP+페이즈 손실로 배치한다. 범위는 0~1로 제한하고, 빈 구간은 Image를 비활성화한다.
- `LocalHealthBarTicks`: 현재 HP와 손실을 알지 못하며 고정 구분선만 그린다. 로스터·기지에서는 비활성화한다.
- `LocalActorHealthView`·로스터·기지·선택 상세: 공개 HP/감광/팀 색·페이즈 손실을 공통 뷰에 전달한다. 관측되지 않은 피해는 공개하지 않는다.
- `LocalCompactHudAuthoring.HealthBar`: 기존 fill 여백을 유지하면서 `Phase damage fill` Image를 만들고 고정 눈금을 마지막 자식으로 둔다. 일반 Apply compact in-game UI 메뉴에서 `LocalBattleSession.prefab`의 HUD와 월드 체력바를 함께 연결한다.

새 원화·텍스처·외부 에셋은 추가하지 않았다. 소스는 프로젝트 C#과 Unity UI의 사전 배치한 Image이며 프리팹 GUID와 기존 팀/예약 색은 유지한다. 전투 데이터와 화면 재생은 분리된 기존 경로를 사용한다.

전체 PlayMode 묶음·실기기·플레이어 빌드·프로파일러 성능 측정은 이번 범위에서 검증하지 않았다.

코드 검증 후 `graphify update .`를 실행해 4080 nodes / 8809 edges로 갱신했다.
