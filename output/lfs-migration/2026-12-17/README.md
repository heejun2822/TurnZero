# Git LFS 변환과 push 복구 — 2026-12-17

GitHub 원격 기준은 `24a52889891852bb1bef4fe3c63e9044cdece5ca`다. 아직 원격에 없는 26개 커밋을 Git LFS 형식으로 재작성했으며 커밋 순서·메시지·원본 에셋 내용은 보존한다. [관리 규칙](../../../Project/VersionControl.md), [이전/새 커밋 해시 대응](object-map.csv).

변환 전 HEAD는 `baa8acf114ae5be468eafd27a38116aecabb944c`, 이력 변환 직후 HEAD는 `902b8b2ea90d698ce8e9530a05de24f8c64f2214`다. 원본 이력은 로컬 `refs/backup/codex/pre-lfs-20261217`에 남겨 두고 이 복구 참조는 push하지 않는다. 기존 원격 기준점이 새 이력의 조상이므로 강제 push가 필요하지 않다.

## 내용 검증

- 원래 추적 경로 23,732개를 보존하고 바이너리 7,730개를 LFS 포인터로 전환했다.
- 현재 트리의 고유 LFS 객체는 7,585개, 원본 합계는 4,856,837,714 bytes다. 중복 파일은 같은 객체를 공유한다.
- 모든 LFS 캐시의 SHA-256과 원래 Git blob SHA-1을 대조했다. 작업 폴더에도 포인터 대신 같은 원본 데이터를 복원해 전체 파일 해시를 확인했다.
- Unity `.meta` 11,769개의 Git 객체 ID는 바뀌지 않았다. `.prefab`, `.unity`, `.mat`, `.asset`, 코드·문서는 일반 Git에 유지한다.
- `ProjectPlan.md`·`PlanTemplate.md`의 로컬 SHA-256이 유지됐고 기존 추적 제외 규칙도 보존한다.
- Git LFS의 객체/포인터 검사도 통과했다. [내용 검증 JSON](validation.json).

변환 중 Unity 자동 새로고침을 잠시 중지했고 원본 복원 후 LocalLobby 비변경·Play 정지 상태로 되돌렸다. 모델·오디오·텍스처의 내용이 동일하므로 게임 테스트를 다시 실행하지 않았다.

## 원본 업로드

Git LFS 서버의 **7,585/7,585 객체, 약 4.9GB 업로드 완료** 응답을 확인했다. 정상 Git push 전에 원본 객체를 먼저 올렸으며 로컬 복구 참조는 업로드 대상에서 제외했다.

## 실행 도구

변환 전 미푸시 객체의 저장 크기는 약 3.01GiB였고, 변환 후 일반 Git blob은 약 **9.78MiB**다. 압축 전 텍스트/포인터 합계는 약 180.84MiB다. 이는 로컬 객체 저장 기준이며 실제 push pack 크기와 다를 수 있다. 원본 약 4.52GiB는 LFS로 별도 전송한다. [전송 대상 측정](git-payload.json).

설치된 Git LFS 3.0.2는 알려진 이력 변환 성능 회귀가 있어, 공식 GitHub 배포본 **3.8.1 Windows amd64**를 임시 도구로 사용했다. ZIP SHA-256은 공식 릴리스 API의 `5bb771c12b3dacc535e912d0270a010c209d4da2e63819c5918e3547c2defed9`와 일치한다. 시스템 Git/LFS 실행 파일은 교체하지 않았다. [공식 수정 기록](https://github.com/git-lfs/git-lfs/blob/main/CHANGELOG.md#310-14-feb-2022).

이전 커밋과 기존 Git pack, 로컬 복구 참조는 남겨 두었다. 따라서 원격에 보낼 Git 데이터는 작아져도 로컬 `.git` 디렉터리 전체가 즉시 작아지는 것은 아니다. 향후 같은 환경을 clone할 때는 Git LFS 설치와 원본 다운로드가 필요하다.
