# 아트 제작 도구

## 무료 로컬 Blender 제작

Blender에서 Python 스크립트를 실행해 모델·재질을 만들고 FBX와 미리보기를 생성한다. Blender 자체의 Python과 기본 내보내기 기능을 사용하므로 별도 Python 패키지, MCP 서버, 외부 AI 계정이나 생성 크레딧은 필요하지 않다.

현재 개발 PC에는 공식 Windows MSI 설치판 Blender 5.3.1을 `C:\Program Files\Blender Foundation\Blender 5.3`에 설치했다. Windows의 설치된 앱 목록에 등록되어 있으며 시작 메뉴에서 Blender를 검색하거나 바탕 화면의 Blender 바로가기로 편집기를 연다. GUI 바로가기는 `blender-launcher.exe`, Codex의 사용자 `BLENDER_PATH`와 `%USERPROFILE%\.local\bin\blender.cmd`는 같은 설치 폴더의 `blender.exe`를 사용한다. 이전 포터블 버전은 정식 설치판 검증 후 제거했다. 다른 PC에서는 공식 Blender를 설치하고 `blender` 명령 또는 실행 파일의 전체 경로를 사용한다.

프로젝트 루트에서 설치 및 제작 기능을 확인한다. 출력 폴더는 새 경로여야 하며 기존 파일을 덮어쓰지 않는다.

```powershell
blender --version
$blenderOutput = Join-Path 'output/blender-setup' (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
blender --background --factory-startup --python-exit-code 1 --python Tools/Art/Verify-Blender.py -- --output $blenderOutput
```

검사 스크립트는 1m 큐브의 `.blend`, FBX, CPU 렌더 PNG, `verification.json`을 만든다. FBX 재임포트 후 메시 수·크기·바닥 피벗·재질·삼각형 수를 검사한다. `--python-exit-code 1`은 제작 스크립트의 예외를 실패 종료 코드로 전달하므로 Codex가 실패를 판별할 수 있다. 검증 모델은 Unity 씬에 연결하지 않는다.

실제 에셋은 `$turnzero-assets` 스킬의 저장 경로와 LFS 규칙을 따른다. Blender 편집 원본은 `Tools/Art/Sources/<AssetId>`, 게임용 FBX는 `TurnZero/Assets/ProjectFiles/Art/Models/<AssetId>`에 둔다. 새 스크립트는 `blender --background --factory-startup --python-exit-code 1 --python <스크립트 경로> -- <스크립트 인자>`로 실행한다. `--factory-startup`은 사용자 시작 파일 대신 기본 설정으로 실행하며 설정 파일을 저장하지 않는다. 직접 편집할 때는 바탕 화면/시작 메뉴의 Blender 앱 또는 `blender-launcher.exe`로 `.blend` 파일을 연다.

## 기존 임시 전투 아트

- `TurnZero/Assets/Resources/PrototypeUI/portrait-atlas.png`: 내장 `imagegen` 도구로 생성한 2×2 초상화 아틀라스. 위쪽부터 Guardian, Scout, Ranger, Support 순서로 잘라 HUD에서 사용한다.
- 같은 폴더의 액션·기지·무기·숫자 배지 PNG는 `Create-PrototypeIcons.ps1`의 벡터 도형으로 생성한다. 프로젝트 루트에서 `& 'Tools/Art/Create-PrototypeIcons.ps1'`로 다시 만들 수 있다.
- 편집기 전용 `BattlePrefabBuilder`가 돌·잔디 타일, 성벽·나무, 성과 네 가지 캐릭터 외형을 임시 메시로 만든다. 메시·재질·잘라낸 초상화는 `Assets/ProjectFiles/Art/Prototype`에 저장하고 모델과 UI는 프리팹으로 씬에 배치한다. 런타임 `BattleWorldView`는 배치된 오브젝트의 표시를 갱신한다. 주변 장식은 이동·시야·공격 규칙에 영향을 주지 않는다.
- Guardian / Scout / Ranger / Support는 현재 외형 구분용 이름이다. 캐릭터별 능력 차이·장비 보너스는 아직 없다. HP·피해·거리·AP는 기존 임시 규칙을 사용한다.
- 초상화의 원본 생성 파일은 Codex 생성 이미지 폴더에 보존하고, 게임이 사용하는 사본은 프로젝트 안에 저장했다.

## 초상화 생성 프롬프트

```text
Use case: stylized-concept. Asset type: one square 2 by 2 character portrait sprite atlas for a 3D fantasy tactics game's dark teal HUD. Create a SINGLE texture containing four equal square portrait panels, with exact panel borders at the horizontal and vertical midpoint, no gutters. Each quadrant is a separate chest-up low-poly 3D RPG character render, centered, fills its panel, clean faceted angular forms, polished but placeholder game art, soft studio light. Top left: armored guardian, closed silver helmet with narrow dark visor, teal tabard, steel shoulder armor. Top right: young scout wearing a muted olive hood with gold trim, brown leather armor, teal scarf. Bottom left: ranger with teal hood, brown leather straps and a bow over shoulder. Bottom right: support mage, white hood edged with teal and gold, small cyan crystal staff. All friendly adventurers, coherent visual style, three-quarter view facing slightly toward center of their own portrait. Each panel has the same near-black blue background (#0b151d), no decorations. No text, numbers, frames, logos, UI, watermarks, weapons crossing quadrant boundaries. Output a square atlas with four equal quadrants only.
```
