# AP 수정 한 줄·5개 그룹

DEC-184 / R-UI-03·18 / TC-186. 현재 패널 폭을 유지하면서 AP 수정 25개를 한 줄에 표시한다.

- [가로 실제 화면](battle-ko.png), [세로 실제 화면](battle-portrait-ko.png). 원래 로비 Quick deploy 후 실제 2개 명령을 예약했다. 사용 가능 3·예약 7·빈 용량 15이며 합성/생성 이미지가 아니다.
- 1600×900에서 패널 폭 **412.8px**, 앵커 (0.73,0.06)~(0.988,0.48)는 기존과 같다. 기본 간격 **1.5**, 5개 단위 경계 **4.5**이며 25개가 한 줄에 들어간다. [실측/설정](layout.json)
- 원본 `ap.png` **256×256**과 아이콘 시트는 유지한다. `ApGauge.asset`은 같은 텍스처의 가시 픽셀 전체+2px 패딩인 **120×179** rect를 참조하는 Unity 텍스트 Sprite다. PNG 복사/픽셀 변형은 없다. 아이콘 비율을 유지하면서 투명 여백만 표시에서 제외한다.
- LocalCompactHudAuthoring이 원본 알파로 표시 rect를 생성/갱신하고, LocalApPanel.RefreshPipLayout을 프리팹과 실행 중 화면 크기 변경에서 함께 사용한다. 균일 간격 Grid 자동 배치는 끄고 5개 단위의 추가 간격을 직접 배치한다. 기존 숫자·청록/앰버/회색 의미·선택 독립 패널·인벤토리·준비 버튼은 유지한다.

## 검증

- [전체 EditMode](editmode.json) **177/177**. 원본의 모든 가시 픽셀이 표시 rect 안에 있고 같은 텍스처를 사용하는지 확인했다.
- [인게임 조작 PlayMode](smoke-tests.json) **30/30**. 가로/세로에서 모든 아이콘의 y·양 끝·겹침 없음·5개 경계의 동일한 추가 간격, AP 예산·색·예약/취소와 화면 독립성을 확인했다.
- [컴파일](compile.json): 오류 0, 기존 사용 중단 API 경고 9.
- 원본/촬영 PNG의 Git LFS 적용을 확인했다. ApGauge.asset/.meta는 YAML/메타데이터이므로 일반 Git이다. 원본 AP PNG 변경은 없다.
- 폰트/CSV는 작업 시작 사본으로 복원해 기존 변경을 보존했다. LocalLobby 비변경·한국어·Play 정지·RunInBackground false로 복귀했다. [최종 상태](final-state.json)·[콘솔](final-console.json). Graphify 4,052 노드/8,731 간선으로 갱신했다.

전체 PlayMode·모바일 실기기·플레이어 빌드는 미검증이며 커밋/푸시하지 않았다.
