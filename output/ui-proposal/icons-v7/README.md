# TurnZero UI 아이콘 v7

- 개별 아이콘 16개: 256×256 RGBA PNG. 시트: 1024×1024 RGBA PNG.
- 4열×4행, 셀 256×256, 간격·외곽 여백 0. 좌표와 해시는 manifest.json 참조.
- 1행: ap / phase / cooldown / damage
- 2행: range / area / move / attack
- 3행: skill / equipment / craft / wait
- 4행: material / base / health / close

사거리(사분호와 화살표), 공격(X자 쌍검), 스킬(큰 사각별과 작은 별)을 수정했다.
HP용 하트는 별도 health.png이며, 피해는 기존의 금이 간 하트 damage.png를 유지한다.
시트의 기존 inventory 칸은 더 이상 쓰지 않는 가방 대신 health로 교체했다.

사용자가 승인한 로컬 합성 방식으로 제작했다. 개별 PNG를 먼저 저장하고 다시 읽어,
시트와 UI의 모든 해당 위치에 같은 파일을 사용했다. UI에는 표시 크기와 색상만 적용했다.
build-v7.ps1로 v6 원본에서 재현할 수 있다. 이미지 생성 모델은 사용하지 않았다.

검증: 개별 PNG의 실제 256×256 크기, 시트의 1024×1024 크기와 모든 셀의 RGBA 픽셀 일치,
두 상태 메인 패널 전체의 픽셀 일치를 확인했다. 로스터 명령 박스는 76×32이며 초상화와
같은 열 중심을 사용한다. 아래쪽 여백은 12px이다.

산출물은 PNG 에셋과 UI 시안이며, Unity 런타임 UI 구현은 이번 작업에 포함하지 않는다.
