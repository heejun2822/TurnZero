# Git LFS로 대용량 에셋 관리

모델·텍스처·오디오·폰트 원본·영상·압축 파일은 루트 `.gitattributes`의 확장자 규칙으로 Git LFS에 보관한다. `.meta`, `.prefab`, `.unity`, `.mat`, `.asset`, 코드와 문서는 일반 Git에 남긴다. 특히 Unity GUID를 가진 `.meta`는 에셋과 함께 커밋하고 LFS로 바꾸지 않는다.

## 작업 환경 준비

다른 PC에서는 [Git LFS](https://git-lfs.com/)를 설치하고 새 터미널을 연 뒤 다음을 실행한다. `git lfs version`이 정상적으로 버전을 출력하면 이미 설치된 상태이므로 재설치할 필요는 없다. `git lfs install`은 해당 PC의 사용자 계정에서 처음 사용할 때 한 번 실행한다. [공식 설치 안내](https://docs.github.com/en/repositories/working-with-files/managing-large-files/installing-git-large-file-storage).

```sh
git lfs version
git lfs install
```

루트 `.gitattributes`는 저장소에 포함되어 모든 PC에서 같은 LFS 규칙을 사용한다. 다른 PC에서 확장자를 다시 등록하거나 이력을 LFS로 다시 변환할 필요는 없다. 기본 설정에서는 clone/pull할 때 실제 에셋도 자동으로 내려받는다.

### 처음 clone하는 PC

Git LFS 초기화를 마친 뒤 프로젝트를 clone한다. clone이 완료되면 저장소 루트에서 `git lfs pull`을 실행해 현재 버전에 필요한 에셋 원본을 모두 받은 뒤 Unity를 연다.

```sh
git clone https://github.com/heejun2822/TurnZero.git
cd TurnZero
git lfs pull
```

### 이미 clone한 저장소를 pull하는 PC

기존 저장소 루트에서 다음을 실행한다. 이 위치에서 `git lfs install`을 실행하면 해당 저장소의 pre-push hook도 설정된다. 이미 초기화한 저장소에서는 이후 일반적인 `git pull`과 `git push`를 사용하면 된다.

```sh
git lfs install
git pull --ff-only
git lfs pull
```

`git pull --ff-only`가 이력 분기로 실패하면 로컬 변경과 커밋을 보존한 채 이력 차이를 먼저 확인한다. 강제 reset으로 해결하지 않는다.

### 에셋 원본 확인과 누락 복구

`git lfs pull`은 현재 체크아웃한 버전에 필요한 LFS 객체를 내려받아 작업 폴더에 적용한다. clone/pull 시 다운로드를 건너뛰었거나 에셋 파일에 `version https://git-lfs.github.com/spec/v1`로 시작하는 짧은 텍스트만 들어 있다면, Unity를 열기 전에 저장소 루트에서 다시 실행한다. `git lfs checkout`만으로는 누락된 원본을 다운로드하지 않는다. [명령 설명](https://github.com/git-lfs/git-lfs/blob/main/docs/man/git-lfs-pull.adoc).

```sh
git lfs pull
git lfs ls-files
git lfs fsck --objects --pointers HEAD
```

`git lfs ls-files`로 추적 목록을 확인하고 `git lfs fsck`로 현재 커밋의 포인터와 로컬 LFS 객체 무결성을 검사한다. 다운로드가 실패하면 GitHub 접근 권한과 오류 메시지를 확인하고 원본을 받은 뒤 Unity를 연다.

실제 에셋이 필요한 작업 폴더와 LFS 객체 캐시에 각각 공간이 필요하다. LFS 전환이 로컬 저장 공간을 즉시 줄이는 것은 아니다. `ProjectPlan.md`와 `PlanTemplate.md`는 계속 로컬 전용이며 `.gitignore`에서 제외한다.

## 커밋과 push

일반적인 `git add`, `git commit`, `git push`를 사용한다. Git에는 작은 포인터가 저장되고 pre-push hook이 원본 객체를 먼저 올린다. `.gitattributes`도 함께 버전 관리하며, 새 바이너리 형식을 추가할 때는 `git lfs track "*.확장자"`로 규칙을 추가한다. Unity YAML 전체를 LFS로 묶지 않는다.

확인은 `git lfs ls-files`, `git lfs status`, `git lfs fsck --objects --pointers HEAD`로 한다. 게임용 오디오 사본도 실제 WAV 데이터는 LFS, 선택/볼륨/출처 Manifest와 관련 코드는 일반 Git에 저장한다.

## 2026-12-17 변환 범위

원격 `master`의 기존 이력은 그대로 두고 미푸시 26개 커밋만 재작성했다. 커밋 순서·메시지와 에셋 데이터는 유지하며 해시는 바뀐다. 이미 공유된 바이너리도 새로 작성된 이력에서 LFS 형식으로 관리하므로 기존 공유 커밋에 강제 push를 하지 않는다.

변환 전 원본은 로컬 `refs/backup/codex/pre-lfs-20261217`에 보관한다. 이 복구 참조는 원격에 push하지 않는다. [해시 대응과 검증 기록](../output/lfs-migration/2026-12-17/README.md).

Git LFS 3.0.2의 변환 성능 회귀를 피하기 위해 공식 3.8.1 Windows 휴대용 배포본의 SHA-256을 검증해 이번 작업에 사용했다. 시스템 Git/LFS 실행 파일은 교체하지 않았다. 같은 이력 변환을 수행할 때는 3.1 이상을 사용한다. [공식 수정 기록](https://github.com/git-lfs/git-lfs/blob/main/CHANGELOG.md#310-14-feb-2022).
