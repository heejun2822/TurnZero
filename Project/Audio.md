# 전투·UI 효과음

2026-12-17 / DEC-174 / R-UI-41. `External/Sci-Fi Game Sound Effects`의 600개 WAV와 `External/Imphenzia/Blasters`의 4,368개 WAV를 조사했다. 긴 앰비언스·괴물 음성·엔진 루프는 이번 전술 재생에 넣지 않는다. 초기 메카·무기·에너지·UI의 35개 상황에 52개 클립을 선정했고, 2026-12-22 / DEC-179에서 마감 알림을 보완해 현재 36개 상황·53개 클립을 사용한다.

## 원본과 게임용 사본

원본은 보존한다. `Tools/Audio/prepare_sfx.py`가 `Art/Audio/Sfx`에 mono·44.1kHz·16bit WAV 사본을 만든다. 선행 무음과 긴 꼬리를 줄이고 시작/끝 페이드와 피크/RMS 기준 레벨 보정을 적용한다. 사본 합계 약 2.64MiB이며 PCM float로 미리 푼 실행 메모리는 더 크다. 전체 원본 폴더가 이 용량으로 줄었다는 뜻이 아니다.

`Tools/Audio/SfxManifest.json`에 모든 원본 경로·잘라낸 시작/길이·피크·게임 사본·이벤트 ID·볼륨·최소 간격을 기록한다. 게임은 이 JSON이나 외부 원본을 런타임에 읽지 않고 `Data/BattleAudio.asset`의 AudioClip 참조를 사용한다. 짧은 사본은 DecompressOnLoad·PCM·preload로 임포트한다.

## 상황과 선택

| 상황 | 선택한 소리와 원본 계열 |
|---|---|
| 캐릭터 선택 | UI select_click_01 |
| 일반 버튼 | UI blip_button_simple_01. 의미 있는 선택/확정음이 같은 프레임에 있으면 일반 클릭 생략 |
| 예약/준비 확정 | UI confirm_upgrade_04 |
| 대기 전환/지정 취소/준비 취소 | UI cancel_negative_03 |
| AP 부족·잘못된 대상 등 | UI cancel_negative_07. 번역된 문장이 아닌 LocalMessage 키로 판별 |
| 턴 시작/공개 페이즈 | UI notification_03 / blip_notification_02 |
| 계획 마감 10초 | UI notification_04, 약 0.89초의 경고음. 턴당 1회 |
| 마지막 5~1초 | UI beep_button_01, 약 0.064초의 짧은 비프를 표시 초마다 1회 |
| 승리/패배/무승부 | confirm_upgrade_10 / cancel_negative_06 / 짧은 에너지 완료음 |
| Vanguard 이동/공격/스킬 | servo_01/02 / Imphenzia Short Average LowMid·Mid / magic_spell_impulse_01/02 |
| Shade 이동/공격/스킬 | motion_metal_01/02 / Imphenzia Short Average High_003/004 / energy_whoosh_03/04 |
| Pyre 이동/공격/스킬 | tank_01/02 / rocket_mono_01/02 / flamethrower_mono_02/03 |
| Binder 이동/공격/스킬 | motion_metal_03/04 / lasergun_mono_07/08 / magic_spell_frozen_01/02 |
| Deadeye 이동/공격/스킬 | servo_04/05 / rifle_mono_03/04 / lasergun_mono_20/21 |
| 공개 착탄/불 지대 피해 | sparks_deactivation_01/02 / magic_spell_fire_02. 광역 공격도 타일마다 복제하지 않음 |
| 공개 유닛·기지·설치물 파괴 | mechanism_broken_03/05. 관측 상태에서 HP가 양수→0으로 변할 때 |
| 부활 | magic_spell_healing_01 |
| 장비 제작 | mechanism_piston_single_02 |
| 설치 실행/설치 완료 | mechanism_airlock_01 / energy_appear_01 |
| 포탈 이동/위치 교환 | mechanism_portal_03 / energy_whoosh_02 |
| 보이는 아이템 획득 | UI confirm_upgrade_02 |

Shade의 실제 은신 스킬은 Skill 대신 `STEALTH MOVE` 이동 큐를 사용한다. 공개된 출발이 있는 최초 이동에만 활성음을 더하고 같은 턴의 후속 스텝에서는 반복하지 않는다. 설치 중/완료와 아이템은 기존 공개 상태 전환을 따르며 상시 루프를 추가하지 않는다. 전체 원본·변형별 대응은 Manifest가 기준이다.

## 중첩과 공개 정보

- 씬당 고정 AudioSource 10개를 재사용한다. 동시 상한은 이동 1·행동 3·착탄/파괴 2·UI 2·시스템 1이다.
- 이동음은 최대 0.32초이며 전체 이동 그룹에 최소 0.12초 간격을 둔다. 같은 스텝의 여러 유닛은 첫 공개 이동을 대표음으로 사용하고 다음 스텝은 다시 재생한다. 기체마다 반복 루프를 겹치지 않는다.
- 같은 효과음의 재호출도 별도 간격으로 제한한다. 발사/이동 변형은 순환하고 피치는 0.98~1.02로 작게 달리하며 게임 난수를 소비하지 않는다.
- 원본 레벨 보정 외에 효과별 볼륨과 공통 0.7 gain을 적용한다. 시스템 안내 중 월드 효과는 0.45초 동안 0.55배로 낮춘다. 새 시스템 안내는 이전 안내를 교체한다.
- 2D 재생으로 카메라 줌 때문에 소리가 사라지지 않게 하고 공개 타일 기준 약한 좌우 패닝만 적용한다. OS/사용자의 AudioListener 음량·음소거는 바꾸지 않는다.
- `BattleAudio`는 공개된 BattleView와 CueRequested/ImpactRequested만 소비한다. 숨은 발사자는 전용 무기음을 내지 않고 공개된 착탄만 일반 소리로 재생한다. 시야 밖 위치를 공간 오디오 좌표로 사용하지 않는다.
- 빠른 재생·재시작·시점 변경·비활성화·씬 종료에 잔음을 정리하고 이벤트를 해제한다. 시점 변경 때 처음 관측한 상태의 과거 효과음을 재생하지 않는다.

## 타이머 알림

경고색과 알림은 공통 `GameDefinitions.PlanningWarningSeconds`(10초)를 사용한다. 화면의 올림 처리한 남은 초와 같은 기준으로 10초에 경고하고 5·4·3·2·1초에는 짧은 비프를 재생한다. 5초 이하에서 처음 준비에 들어가면 긴 경고음 대신 해당 초의 비프만 재생한다. 프레임 지연으로 지나간 초는 몰아서 재생하지 않는다. 같은 초의 UI 갱신·언어/시점 변경은 반복 재생하지 않으며 다음 턴·재시작에서 알림 상태를 초기화한다. 일시정지·자기 팀 준비 완료·시뮬레이션·배치/종료·0초에서는 새 알림을 재생하지 않는다. 시스템 그룹의 기존 우선순위·월드 효과음 덕킹을 재사용하며 사용자 음량은 바꾸지 않는다. [후속 화면·사운드·검증](../output/hud-countdown/2026-12-22/README.md).

## 관리 지점

`BattleAudioLibrary`는 선택·볼륨·간격 데이터, `LocalSoundPlayer`는 재생 풀과 중첩/믹스, `BattleAudio`는 공개 전투·시스템 이벤트 연결, `LocalUiSoundButton`은 실제 Button 클릭 연결을 담당한다. `BattleSession.CurrentMessage`는 기존 메시지 객체를 읽기 전용으로 노출하며 판정·시뮬레이션 순서·예약 규칙은 바꾸지 않는다.

새 사본 생성 후 **TurnZero → Local Playtest → Apply battle and UI sounds**를 실행한다. 이 메뉴는 라이브러리와 로비/전투 프리팹을 갱신한다. 전장/UI 생성·스킨 갱신에도 연결을 보존한다. Inspector에서 `BattleAudio.asset`의 Volume/MinimumInterval/Clips를 편집할 수 있으나 적용 메뉴를 다시 실행하면 Manifest 값으로 돌아간다.

[샘플과 검증 결과](../output/audio/2026-12-17/README.md). BGM·앰비언스·볼륨 설정 UI는 이번 요청 범위에 추가하지 않는다. 실제 출력 장치별 청감·모바일 성능은 별도 확인 대상이다.
