# TurnZero UI 시안 v4

- 제작 방식: 내장 ImageGen 이미지 편집
- 목적: 사용자 지정 아이콘을 반영한 구현 전 UI 시안. 게임 코드와 기획 문서는 변경하지 않는다.
- 결과: turnzero-ui-selected-v4.png / turnzero-ui-unselected-v4.png
- 페이즈 모양 기준: references/phase-route-reference.png (사용자 첨부 원본을 복사해 보관)

## 아이콘 기준

| 용도 | 모양 |
|---|---|
| 공격 | 기존 피해 아이콘의 단일 검 |
| AP | 뾰족한 위/아래 끝과 면 분할이 있는 수정/보석 |
| 페이즈 | 사용자 첨부 이미지의 원형 체크포인트를 연결하는 둥근 굴곡 경로 |
| 피해 | 가운데 금이 간 하트 |
| 사거리 | 두 타일 사이의 수평 양방향 화살표 |
| 범위 | 중심 타일 하나에서 상하좌우로 뻗는 바깥 방향 화살표 |
| 쿨다운 | 기존 스톱워치 유지 |
| 대기 | 기존 모래시계 유지 |

- 공격 아이콘은 W 버튼, 아군 로스터 예약 배지, 전장 예약 표시에서 같은 검으로 맞춘다.
- AP 수정 모양은 스펙 표 AP 셀, 메인 창의 25개 AP 표시, 예약 AP 숫자 옆 표시에 공통 사용한다.
- AP는 청록 사용 가능6 / 호박 예약8 / 어두운 회색 빈칸11로 합계25개이며 보유14/상한25이다.
- 인벤토리의 제작 재료 큐브와 AP 수정은 구분한다.
- 스펙 표는 윗줄 AP4/페이즈3/쿨다운1, 아랫줄 피해6/사거리2/범위1의 아이콘+수치 3열×2행을 유지한다.
- 선택/선택 해제 상태에서 메인 창의 외곽 위치/크기와 내부 배치는 유지한다.
- 로스터 회색 테두리와 선택된 아군 청록/적 빨강 기준, 밝은 회색 예약 배지, 대기 아이콘만 표시하는 기준을 유지한다.
- R 제작/장비 사용, T 대기 예약, Esc 목표 지정만 취소, 직접 표시하는 슬롯 인벤토리 기준을 유지한다.

## 선택 상태 편집 프롬프트

```text
Use case: precise ui-mockup icon replacement, TURNZERO v4.
INPUT1 is the EDIT TARGET: the existing v3 selected-character screenshot.
INPUT2 is a SHAPE REFERENCE supplied by the user for the PHASE icon only: a winding rounded route with three hollow circular checkpoints. Do not copy its white square background; adapt its shape as a small pale monochrome icon on the dark HUD.

Preserve the complete1672x941 16:9 composition of image1, battlefield/camera/characters, portraits, Korean text, current selected friendly1, fog/ghost enemy2, all panel positions/sizes, borders, paragraph, inventory, timer and all values. These are icon changes only, not a layout redesign.

Replace the following six icon categories consistently:
1. ATTACK = a SINGLE DIAGONAL SWORD. Reuse exactly the recognizable sword silhouette currently used for DAMAGE in input1's BREACH stat table. Put it in W공격 button, own roster portrait3's reserved action badge, and friendly3's floating reserved action badge on the board. Preserve their2AP cost. NO crosshair for attack.
2. AP = a FACETED GEM/CRYSTAL: a simple readable upright pointed hexagonal crystal, symmetrical pointed top/bottom, with2 or3 subtle internal facet lines, compact outline and clear silhouette. It must read as gemstone/crystal rather than a plain square, lightning bolt or crafting cube. Replace the lightning icon in the common stat row with a pale-gray version of this crystal beside4. The identical crystal shape also replaces EVERY resource pip in the MAIN AP window and the small reserved marker next to8. Main available crystals cyan, reserved crystals amber, unavailable crystals dark gray with subdued visible facet outline. Same geometry/facet lines, only colors differ. Do not alter inventory's material CUBE (it is not AP).
3. PHASE = the exact family of the user reference shape: a thick continuous rounded zigzag/S-route joining THREE hollow round checkpoints, one at top-left, one near center and one bottom-right. Copy the reference's recognizable winding course and hollow nodes, adapting to a pale-gray32px icon with consistent stroke thickness, no black-on-white background rectangle. Replace the STACKED LAYERS icon at middle cell of top stat row with this route glyph, value3 remains. NO hourglass for phase; NO stacked sheets; NO tiny written1/2/3 inside the icon.
4. DAMAGE = a CRACKED HEART. Recognizable heart silhouette with a contrasting jagged crack through center, pale-gray, distinct from sword. Replace the old sword in lower-left stat cell with cracked heart, value6 remains.
5. RANGE = TWO SMALL TILE SQUARES with a HORIZONTAL DOUBLE-HEADED ARROW BETWEEN THEM. Diagram: [tile] <--> [tile]. Both end tiles and the connecting left/right arrow must be readable at small size. Use small square/diamond tile outlines and a clear twoheaded horizontal connecting arrow. Replace the crosshair in lower-middle stat cell, value2 remains. Do NOT make a standalone crosshair or merely an arrow without the two tiles.
6. AREA = ONE CENTRAL TILE with FOUR ARROWS radiating UP, DOWN, LEFT and RIGHT. Exactly one central square/diamond tile; four short stems extend outward and have arrowheads pointing AWAY from tile. Replace the five-square plus icon in lower-right stat cell, value1 remains. This must clearly differ from range's TWO tiles + horizontal arrow: range is two-ended, area is centered with four directions. Do not draw five tiles anymore.

STAT TABLE retains exactly3columns x2rows, icons+numbers only, no labels:
TOP: facetedCRYSTAL4 | three-nodeROUTE3 | STOPWATCH1.
BOTTOM: CRACKEDHEART6 | TWO-TILES-and-DOUBLE-ARROW2 | CENTRAL-TILE-and-FOUR-OUTWARD-ARROWS1.
Keep cooldown STOPWATCH unchanged. Keep WAIT HOURGLASS unchanged (user has not requested changing wait here). No words such asAP/phase/damage/range/area in the stat cells. Keep BREACH title and existing2-line skill description.

MAIN AP WINDOW keeps EXACT same outer rectangle and INTERNAL LAYOUT as input1. Large cyan6AP at left,5x5resource grid at right, small AMBER CRYSTAL8 followed by vertical separator and14/25 on one baseline below big6AP. Only icon shape changes from squarepips to crystals; DO NOT move, resize, redesign or change text. Grid must contain EXACTLY25 equally sized separate pointed faceted CRYSTALS in5rows5columns, spacing avoids touching; exactly6cyan,8amber,11dark:
row1 C C C C C
row2 C A A A A
row3 A A A A D
row4 D D D D D
row5 D D D D D.
C=cyan available,A=amber reserved,D=dark unavailable. All25 should have the same gem silhouette, including empty/dark ones, no remaining rounded-square pips. The small amber marker next to8 must be the same crystal too. 6+8=14 of25.

Preserve all earlier approved rules: enemy portrait borders ALL gray, only selected own portrait1 cyan; own reserved action badges same size rounded dark boxes and uniformly pale-gray symbols/text, no ticks and no yellow icons; badge list flame4AP,boot2AP,SWORD2AP,hourglassonly,hourglassonly. Same pale-gray floating order badges, waits show noAP. Qboot2AP,W sword2AP,E flame4AP,R hammer craft costmaterialcube1,T hourglass0AP in the command buttons. Main2x4inventory slots still has cubequantity2 plus7empty. Keep Esc目标 instruction in existing Korean 'Esc 목표 지정 취소'. No extra UI or explanations.
Tiny top-right version caption becomes 'UI CONCEPT / 선택 상태 · v4'. Keep everything else unchanged. High quality crisp icon forms and typography.
```

## 페이즈 아이콘 보정 프롬프트

```text
Use case: tiny precise UI icon correction. Image1 is the EDIT TARGET, the finished TURNZERO v4 selected-state screenshot. Image2 is the user's PHASE ICON SHAPE REFERENCE.
Preserve image1's entire resolution, composition, all text, geometry, portraits, battlefield, all main-window crystal AP grid, all icon replacements and all panel positions exactly. Make ONLY this single small correction inside the phase icon in the TOP MIDDLE cell of the BREACH3x2stat table, next to the number3:
The current winding route has a hollow circular checkpoint at the start and at the end, but the CENTER checkpoint is missing. Add ONE small hollow circle ON THE MIDDLE HORIZONTAL RUN of that winding route, matching the reference's middle checkpoint. The final PHASE glyph has exactly THREE visible hollow circular nodes joined by the same rounded continuous S-shaped route: start upper-left, middle center, end lower-right. Pale-gray ring, dark background through hole. Keep all nodes legible. Do NOT replace the entire layout or touch any other icon/value. APcrystal4,STOPWATCH1,crackedheart6,two-tiles-doublearrow2,central-tile-fourarrows1 all remain. Do not add extra text or change main dock. Everything else unchanged.
```

## 선택 해제 상태 편집 프롬프트

```text
Use case: precise UI state edit. The single attached TURNZERO v4 selected-state screenshot is the EDIT TARGET. Derive the unselected state by removing only selection-specific elements. Preserve all shared UI pixel geometry, style, colors, content, dimensions and positions. Do not recompose or redesign anything.
ONLY:
1 Remove the entire conditional character/actions/BREACH panel above the main window and fill its vacated area with the same navy scene background.
2 Change own roster portrait1 cyan selection border to the exact same gray as portraits2–5. No portrait in either roster is selected; all portrait borders gray.
3 Remove extra cyan selection glow/ring from battlefield friendly1, retaining its ordinary cyan team base and number.
4 Remove amber range/target tile overlays near friendly1.
5 Remove bottom-center 'Esc 목표 지정 취소' targeting hint and its border.
6 Change tiny top-right caption to 'UI CONCEPT / 선택 해제 · v4'.
KEEP ALL OTHER ELEMENTS EXACTLY:
Main bottom-right window stays at SAME original x/y/width/height, never moves up after removing character panel. Same big cyan6APleft,25 faceted GEM/CRYSTALSright,small AMBER CRYSTAL8|14/25 on baseline, sameTURN04 행동준비00:18header, same2x4inventorycube2+7empty,same준비완료Enterbutton. No plain square AP pips. All crystals have matching upright pointed faceted silhouettes and same spacing. Correct5x5colors: CCCCC / CAAAA / AAAAD / DDDDD / DDDDD.6cyan+8amber+11dark.
Own roster reserved badges unchanged uniform pale-gray glyphs/text in equal rounded gray-outlined boxes: flame4AP,boot2AP,SWORD2AP,hourglassALONE,hourglassALONE. Sword replaces every old attack crosshair; wait has no0AP. Keep same5floating reserved badges over friendlies with same meanings, no ticks or yellowglyphs.
Top-left enemy roster samegrayborders,HPs10/14,5/7,?,?,?,clock2T,base18/30andclock2T,no names/legend. Own base30/30 and5portraitsHPs14/14,7/7,10/10,9/9,6/6 unchanged. Battlefield/camera/light/fog/ghost enemy2clock2T unchanged. No placeholder panel or new labels.
```

