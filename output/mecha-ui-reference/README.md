# 참고 이미지 기준 UI 정리

[전후 비교 갤러리](index.html) · [검수 집계](verification.json)

- 기존 바깥 꺾임 장식을 제거했다. 상세 창 우측 상단은 사다리꼴·빗금, 타이머는 네 모서리 컷과 바깥 굵은 선·빗금을 사용한다. 왼쪽 위에도 같은 빗금을 넣었다.
- 상세 창 X의 테두리를 제거하고 클릭 영역을 유지했다. READY 양 끝에 빗금을 넣고 설정 버튼을 READY 높이의 정사각형으로 맞췄다.
- 로스터·명령 버튼은 미세한 라운드와 우하단 컷 프레임을 공유한다. 로비 캐릭터 카드에도 같은 프레임을 적용했다.
- 양 팀의 카드 폭·초상화·HP 치수와 카드 간격을 맞췄다. 아군만 예약 행동 행만큼 길게 표시한다. 팀 색 초상화 표면·테두리, 배경·테두리 없는 예약 행동, 회색 라운드 관측 턴 배지를 사용한다.
- 기존 메카 5종을 같은 카메라·포즈·조명으로 다시 촬영했다. 불투명 배경이 팀 색을 가리던 문제를 투명 RGBA 출력으로 해결했다. 기존 PNG 경로와 GUID를 유지했다.

표시는 **uGUI Image + TMP**다. 프레임·표면은 에디터에서 생성한 PNG를 **9-slice**로 재사용하고, 작은 사다리꼴·빗금은 고정 크기 스프라이트로 표시한다. 글자와 숫자를 이미지에 굽지 않으며 실행 중 텍스처를 생성하지 않는다. 반복되는 프레임은 이 구성이 모서리·선 두께를 유지하고 수정 범위를 줄이는 데 적합하다. 8종의 작은 공통 스프라이트를 추가했으며 외부 구매·생성 서비스·새 패키지는 사용하지 않았다.

제작 코드는 `LocalMechUiSprites`, 연결·배치는 `LocalMechUiAuthoring`, 초상화 촬영은 `LocalCharacterPortraitAuthoring`이 담당한다. Unity 메뉴 `TurnZero > Local Playtest > Apply mech UI skin`과 `Update character portraits`로 재현한다. 원본 기록은 `Tools/Art/Sources/MechConsole/AssetSource.json`에 있다.

프리뷰의 RGB 출력은 알파를 보존하지 않아, 같은 모델을 검정·흰색 배경으로 렌더한 차이를 선형 공간에서 계산해 투명도를 복원했다. 색 변환은 기존 정적 프리뷰 출력을 사용한다. [Unity 프리뷰 출력 소스](https://github.com/Unity-Technologies/UnityCsReference/blob/master/Editor/Mono/Inspector/PreviewRenderUtility.cs)

EditMode 13개·PlayMode 2개, 총 15개 검사가 통과했다. 관련 결과와 1080p·720p의 카드·버튼 치수, 글리프·여백 검사를 같은 폴더의 JSON에 기록했다. 전후 전투 화면의 카메라·유닛·공개 관측 서명은 같고 `RevealAll=false`다. 기존 곡선 시야·체력·기억 상태바와 게임 판정은 변경하지 않았다. 셰이더 시간까지 고정한 픽셀 일치 비교는 아니다.

독립 PC 빌드·실기기 성능·SpriteAtlas에 따른 드로콜 변화는 측정하지 않았다.
