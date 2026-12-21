# 프로젝트 지침

## 커밋

- 커밋하기 전에 루트의 `CommitConvention.md`를 읽고 해당 규칙을 따른다.
- 실제 커밋에 포함되는 변경을 기준으로 타입과 범위를 선택한다.
- 타입과 범위는 영문 소문자, 변경 내용은 한국어로 작성한다.
- 기본 형식은 `타입(범위): 변경 내용`이며, 범위 생략 조건은 `CommitConvention.md`를 따른다.

## 에셋과 Git LFS

- 새 에셋을 추가하거나 교체할 때 `Project/VersionControl.md`와 루트 `.gitattributes`를 확인하고, 추가할 바이너리 파일의 실제 경로에 `git check-attr filter -- <경로>`를 실행해 LFS 적용 여부를 확인한다.
- 모델, 텍스처, 오디오, 영상, 폰트, 압축 파일 등 LFS 관리 대상 바이너리에 `filter: lfs`가 적용되지 않으면 누락된 확장자를 `git lfs track "*.확장자"`로 등록한다. 확장자 대소문자를 포함해 실제 파일명이 규칙에 일치하는지도 확인한다.
- `.gitattributes` 변경은 해당 에셋과 같은 커밋에 포함한다. 규칙 추가 전에 이미 스테이징한 파일은 `git add --renormalize -- <에셋 경로>`로 다시 스테이징하고, 커밋 전 `git lfs status`와 스테이징된 파일 내용을 확인해 원본 바이너리 대신 LFS 포인터가 저장되는지 검증한다.
- 코드와 Unity 텍스트 에셋(`.meta`, `.prefab`, `.unity`, `.mat`, 텍스트 형식의 `.asset` 등)은 일반 Git으로 유지한다. 에셋 폴더 전체에 LFS를 일괄 적용하지 않는다.

## 코드 작업

- 현재 게임의 기본 네임스페이스는 TurnZero, 에디터는 TurnZero.Editor, 테스트는 TurnZero.Tests를 사용한다.
- SOLID 원칙을 따르며 각 클래스의 책임을 한 문장으로 설명할 수 있게 구분한다.
- 입력, 게임 규칙·상태, 표현, 저장·데이터처럼 책임·수명주기·변경 이유가 다른 영역은 명확한 클래스로 분리한다.
- SOLID를 이유로 구현 하나뿐인 인터페이스, 불필요한 팩토리나 계층을 만들지 않는다.
- 스크립트 파일명과 주요 타입명을 일치시키고 한 파일에는 하나의 주요 타입을 둔다. 공통 상수·enum 모음인 GameDefinitions.cs는 여러 enum을 함께 두는 예외로 한다.
- 공유 상수·enum은 Domain/Definitions/GameDefinitions.cs에서 관리하고, 함수·테스트 전용 상수와 에셋에서 편집하는 밸런스 설정은 해당 책임에 둔다.
- 전투 판정과 화면 재생, 공유 설정 데이터와 경기별 변경 상태를 분리한다. 화면/프레임 순서가 경기 결과를 바꾸지 않게 한다.
- 이벤트 구독·비동기 작업·경기 상태의 수명을 명시하고 재시작/씬 종료 시 정리한다.

- 구조적 코드 수정(모듈, 클래스, 책임 또는 호출 관계 변경) 시 프로젝트 로컬 `karpathy-guidelines`와 `ponytail` 스킬을 함께 적용한다.

## C# 가독성과 서식

- 들여쓰기는 공백 4칸, 중괄호는 다음 줄에 두는 Allman 스타일을 사용한다.
- if/else, for/foreach, while/do, using/lock 등의 본문은 한 문장이어도 중괄호로 감싸고 여러 줄로 작성한다. else if 체인은 유지할 수 있다.
- 필드·이벤트·지역 변수는 선언 하나당 변수 하나를 작성한다. 여러 실행문을 한 줄에 압축하지 않는다.
- var 대신 실제 타입을 명시한다. foreach와 out 변수에도 같은 기준을 적용한다.
- 메서드·생성자·연산자는 블록 본문을 사용하고 메서드 사이에 빈 줄 하나를 둔다. 간단한 속성·자동 속성은 간결한 표현을 허용한다.
- 관련 선언·처리·검증·반환을 빈 줄로 구분한다. 긴 조건식·인자·LINQ·객체 초기화는 문맥에 맞게 줄을 나눈다.
- 줄바꿈한 조건식·인자·메서드 체인은 기준 문장이나 호출보다 공백 4칸을 더 들여쓴다. 기존 들여쓰기를 누적하거나 연산자·화살표의 가로 위치에 맞추지 않는다.
- 여러 줄 람다의 중괄호는 람다를 시작하는 호출 줄에 맞추고, 본문은 중괄호보다 공백 4칸 더 들여쓴다. 내부의 조건식·인자는 같은 기준을 다시 적용한다.
- 이름·직렬화 필드·분기 순서·게임 규칙을 서식 정리 때문에 바꾸지 않는다.
- .editorconfig를 따른다. 외부 에셋과 Unity 생성 코드는 서식 변경 대상으로 삼지 않는다.

## Unity 프로젝트 탐색

- 코드·에셋 조사는 `TurnZero/Assets/ProjectFiles`부터 시작한다. `TurnZero/Assets/Resources`, `TurnZero/Packages`, `TurnZero/ProjectSettings`는 작업에 필요할 때만 확인하고, 외부 에셋인 `TurnZero/Assets/External`은 해당 에셋 작업에만 확인한다.
- Unity 생성 폴더인 `TurnZero/Library`, `Temp`, `obj`, `Logs`, `UserSettings`, `Build`, `Builds`, `MemoryCaptures`, `Recordings`, `ExportedObj`, `ServerData`, `UIElementsSchema`와 IDE 캐시 `.vs`, `.idea`, `.gradle`은 검색·열람하지 않는다. 저장소 전체를 검색할 때도 이 경로를 제외한다. 사용자가 해당 폴더의 문제를 직접 요청한 경우에만 확인한다.

## Graphify

- 코드베이스를 조사하거나 수정하기 전 저장소 루트에 `graphify-out/graph.json`이 없으면 `graphify .`으로 생성한다. `graphify query "<변경 대상에 관한 질문>"`로 관련 구조와 호출 관계를 조회한 뒤 실제 코드를 확인한다.
- 코드 수정과 검증 후 저장소 루트에서 `graphify update .`를 실행해 변경 사항을 그래프에 반영한다.
