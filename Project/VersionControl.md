# Git LFS로 대용량 에셋 관리

모델·텍스처·오디오·폰트 원본·영상·압축 파일은 루트 `.gitattributes`의 확장자 규칙으로 Git LFS에 보관한다. `.meta`, `.prefab`, `.unity`, `.mat`, `.asset`, 코드와 문서는 일반 Git에 남긴다. 특히 Unity GUID를 가진 `.meta`는 에셋과 함께 커밋하고 LFS로 바꾸지 않는다.

## 작업 환경 준비

Git LFS를 설치한 뒤 `git lfs install`을 한 번 실행한다. 보통 clone/pull 때 실제 에셋을 자동으로 받는다. 포인터만 받은 환경에서는 Unity를 열기 전에 다음을 실행한다.

```sh
git lfs pull
git lfs checkout
```

실제 에셋이 필요한 작업 폴더와 LFS 객체 캐시에 각각 공간이 필요하다. LFS 전환이 로컬 저장 공간을 즉시 줄이는 것은 아니다. `ProjectPlan.md`와 `PlanTemplate.md`는 계속 로컬 전용이며 `.gitignore`에서 제외한다.

## 커밋과 push

일반적인 `git add`, `git commit`, `git push`를 사용한다. Git에는 작은 포인터가 저장되고 pre-push hook이 원본 객체를 먼저 올린다. `.gitattributes`도 함께 버전 관리하며, 새 바이너리 형식을 추가할 때는 `git lfs track "*.확장자"`로 규칙을 추가한다. Unity YAML 전체를 LFS로 묶지 않는다.

확인은 `git lfs ls-files`, `git lfs status`, `git lfs fsck --objects --pointers HEAD`로 한다. 게임용 오디오 사본도 실제 WAV 데이터는 LFS, 선택/볼륨/출처 Manifest와 관련 코드는 일반 Git에 저장한다.

## 2026-12-17 변환 범위

원격 `master`의 기존 이력은 그대로 두고 미푸시 26개 커밋만 재작성했다. 커밋 순서·메시지와 에셋 데이터는 유지하며 해시는 바뀐다. 이미 공유된 바이너리도 새로 작성된 이력에서 LFS 형식으로 관리하므로 기존 공유 커밋에 강제 push를 하지 않는다.

변환 전 원본은 로컬 `refs/backup/codex/pre-lfs-20261217`에 보관한다. 이 복구 참조는 원격에 push하지 않는다. [해시 대응과 검증 기록](../output/lfs-migration/2026-12-17/README.md).

Git LFS 3.0.2의 변환 성능 회귀를 피하기 위해 공식 3.8.1 Windows 휴대용 배포본의 SHA-256을 검증해 이번 작업에 사용했다. 시스템 Git/LFS 실행 파일은 교체하지 않았다. 같은 이력 변환을 수행할 때는 3.1 이상을 사용한다. [공식 수정 기록](https://github.com/git-lfs/git-lfs/blob/main/CHANGELOG.md#310-14-feb-2022).
