# 로스터 HP 연속 바

DEC-183 / R-UI-06·23 / TC-185. 아군·적군 로스터의 캐릭터와 기지 바에서 칸 구분을 제거했다. 현재/최대 HP 숫자, 시야 밖 감광, 이번 페이즈의 손실 표시는 유지한다. 손실도 하나의 연속 앰버 구간이며 페이즈 종료 후 비운다. 전장/상세의 눈금은 유지한다.

![실제 화면](battle-ko.png)

LocalHealthBarTicks.Render에 연속 표시 모드를 추가하고 LocalRosterCard/LocalBaseStatusView에서 선택한다. 표시 모드도 mesh 갱신 조건에 포함한다. 프리팹 재저작이나 새 이미지 에셋은 필요 없다.

- [로스터 검사](roster-test.json) **1/1**: 전체/부분/0/미관측 HP 비율·숫자, 양측 캐릭터/기지 구분선 없음, 3 HP 손실의 단일 앰버 quad와 길이, 표시 모드 전환/손실 해제.
- [전장 눈금 검사](world-health-test.json) **1/1**: 균일한 간격·9 HP 손실 칸·해제 동작 유지.
- [컴파일](compile.json): 오류 0, 기존 사용 중단 API 경고 9.
- 실제 로비 Quick deploy와 명령 예약으로 1600×900 화면을 촬영했다. 생성·합성 이미지가 아니다. 촬영 PNG의 Git LFS 적용을 확인했다.
- Graphify 4,045 노드/8,713 간선으로 갱신했다. [최종 상태](final-state.json)·[콘솔](final-console.json).

폰트/CSV는 작업 시작 사본으로 복원해 기존 변경을 보존했다. LocalLobby 비변경·한국어·Play 정지·RunInBackground false로 복귀했다. 전체 테스트·실기기·플레이어 빌드는 미검증이며 커밋/푸시하지 않았다.
