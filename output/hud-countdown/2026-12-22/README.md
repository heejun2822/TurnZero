# 턴 숫자 프레임과 마감 알림

DEC-179 / R-UI-02·41 / TC-179. 상단 왼쪽 프레임에는 `1`, `12`처럼 턴 숫자만 표시한다. 앞자리 0과 TURN/턴 문구를 생략하고 가운데 페이즈와 `/`로 연결하지 않는다. 오른쪽 타이머와 기존 관점 표시를 유지한다.

## 실제 화면

- [한글 1600×900](header-ko.png)
- [영어 1600×900](header-en.png)
- [세로 한글 900×1600](header-portrait-ko.png)

실제 LocalBattle GameView의 ScreenCapture이며 합성하지 않았다. 세 화면은 같은 1턴·보유 AP 10 중 6 예약 상태다. 두 자리 턴 `12`는 자동 검사에서 별도 표시 상태로 검증했다.

## 적용한 SFX

| 시점 | 원본 | 게임 사본 | 길이 / Volume |
|---|---|---|---|
| 10초 진입, 턴당 1회 | `External/Sci-Fi Game Sound Effects/UI/scifi_game_ui_notification_04.wav` | `Art/Audio/Sfx/Warning-1.wav` | 약 0.890초 / 0.45 |
| 마지막 5·4·3·2·1초, 초마다 1회 | `External/Sci-Fi Game Sound Effects/UI/scifi_game_ui_beep_button_01.wav` | `Art/Audio/Sfx/Countdown-1.wav` | 약 0.064초 / 0.40 |

원본 팩은 보존하고 기존 사본 생성 도구·Manifest·BattleAudioLibrary를 사용했다. 선행 무음·긴 꼬리 정리, 페이드, 피크/RMS 보정과 mono 44.1kHz/16bit PCM을 적용했다. 시스템 그룹의 우선순위·1보이스 상한·월드 효과음 덕킹과 공통 0.7 gain을 재사용한다. 현재 전체는 36개 상황·53개 게임 클립, 약 2.64MiB다. [정확한 출처와 변환값](timer-sfx-selection.json).

[알림음 타이밍 예시](timer-sfx-preview.wav)는 적용한 게임 사본과 동일한 효과별 볼륨·공통 gain으로 합성한 10.3초 WAV다. 시작에 10초 경고, 5~9초에 마지막 다섯 비프가 들린다. 실제 게임 출력의 녹음은 아니다.

경고색과 소리는 공통 `GameDefinitions.PlanningWarningSeconds`(10초)를 사용하고 화면과 같은 올림 처리한 남은 초를 기준으로 한다. 일시정지·자기 준비 완료·시뮬레이션·배치/종료·0초에서는 새 알림을 내지 않는다. 같은 초의 갱신/시점 변경에서 반복하지 않고 프레임 지연으로 지난 초를 몰아 재생하지 않는다. 5초 이하에서 시작하면 긴 경고 대신 해당 비프만 재생한다. 다음 턴·재시작에는 상태를 초기화한다.

## 검증

| 범위 | 결과 |
|---|---|
| [전체 EditMode](editmode.json) | 174/174. 프리팹 직렬화 참조·재생성, 모든 오디오의 원본 연결·mono PCM·길이/샘플 레벨, 아이콘/현지화/기존 규칙 포함 |
| [로컬 플레이 PlayMode](smoke-tests.json) | 30/30. 턴 `1`/`12`·별도 PLANNING 텍스트와 프레임 간격, 가로/세로·선택 해제·기존 입력/예약 흐름 포함 |
| [오디오 PlayMode 최종](audio-tests-final.json) | 8/8. 10초 1회·같은 초 중복 없음·5초 비프·건너뛴 초 몰아 재생 없음·일시정지/준비 완료·시점 전환·재시작/다음 턴 재활성화 및 기존 중첩/공개 정보 회귀 포함 |
| [컴파일](compile.json) | 오류 0. 기존 파티클 에디터·외부 Blasters 데모의 사용 중단 API 경고 9건 |

[최초 오디오 검사](audio-tests.json)도 8/8 통과했고, 이후 10초 기준을 공통 상수로 옮긴 뒤 최종 오디오 8개를 다시 실행했다. 두 실행을 별도 항목 수로 합산하지 않는다.

새/교체 WAV와 새 PNG는 기존 LFS 규칙 적용을 확인했다. 새 WAV의 `.meta`는 일반 Git 대상이며 외부 원본과 과거 오디오 검사 자료는 변경하지 않았다. 테스트/촬영 폰트 캐시는 작업 전 사본으로 복원했고 원래 영어 설정·LocalLobby 비변경·Play 정지·RunInBackground false 상태로 돌아왔다. [최종 에디터 상태](final-state.json), [최종 콘솔](final-console.json).

전체 PlayMode 묶음·모바일 실기기·플레이어 빌드와 출력 장치별 청감은 미검증이다. 검증 시점에는 커밋하지 않았다.
