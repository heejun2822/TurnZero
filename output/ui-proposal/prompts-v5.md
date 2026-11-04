# TurnZero UI 시안 v5 — 생성 기록

- 제작: 내장 ImageGen.
- 목적: 아이콘 수정과 동일한 정사각 원본/분리 기준 마련.
- UI 이미지: turnzero-ui-selected-v5.png / turnzero-ui-unselected-v5.png.
- 아이콘 투명 원본/미리보기/분리 좌표: icons-v5/.
- 새 페이즈 참고 이미지: references/phase-steps-reference.png.
- 실제 원본은 1254×1254로 생성되었으므로 (3,3) 시작점의 312×312 셀 4×4로 분리 기준을 맞췄다. 요청 프롬프트의 1024×1024 대신 실제 파일 크기를 기준으로 manifest를 작성했다.
- 투명 원본은 크기나 알파를 후처리하지 않고 그대로 보존했다. 별도의 어두운 배경 미리보기를 생성했다.
- 게임 코드와 기획 문서는 변경하지 않았다.

## 아이콘 시트 생성

```text
Use case: UI icon sprite-sheet artwork for TURNZERO v5.
Create a single SQUARE 1024x1024 TRANSPARENT PNG icon atlas, FOUR columns by FOUR rows. Each cell is exactly256x256 with no gap and no outer border. All16icons are centered on the exact centers of their square cells (x128,384,640,896 and y128,384,640,896). Each icon must fit in an identical192x192 keyline area with32px padding inside its256x256cell; consistent optical weight and centered alignment. No icon touches its neighboring cell. Background TRUE TRANSPARENCY, no white/black/navy rectangle, no checkerboard drawn into the pixels. No cell borders, labels, numerals, text, watermarks or captions.

Reference image1 is the prior full HUD, for icon family/style only. Reference image2 is the USER'S NEW PHASE SHAPE REFERENCE only: three stacked right-pointing arrows offset diagonally downward-right. Do not use the old curving route glyph from reference1 for phase.
Art style: clean small-game-HUD symbols, pale off-white single-color (#E7EDF2) silhouettes/strokes, crisp antialiased edges. Consistent medium-bold stroke and minimal details, clear when rendered at32x32. No gradients, bevels, texture, lighting, ornament or shadow. We need square-cell icons that can later be sliced into equal-sized square images. Preserve the prior recognizable boot, sword, flame, hammer, hourglass, heart and stopwatch shapes. Add the new simpleAP,phase and rectified range per following exact grid.

ROW1, left-to-right:
cell1 AP: very SIMPLE pointed diamond/lozenge crystal, just FOUR outer vertices and at most ONE short interior facet line. No many facets, no hexagonal coffin shape, no fancy gem cluster. It must read as a minimal crystal and remain easy to draw repeatedly as AP pips.
cell2 PHASE: THREE clean RIGHT-POINTING block arrows stacked diagonally down-right like the user's reference. Top arrow shifted left, middle arrow centered, bottom arrow shifted right. Monochrome three-arrow sequence, with small transparent separations so all three distinct arrow silhouettes remain readable. No numbers1/2/3 inside arrows and no red/yellow/green colors; the actual phase value will be outside icon in HUD. NO winding route or checkpoints.
cell3 COOLDOWN: round stopwatch with small top knob and simple clock hand, matching prior HUD. Not hourglass.
cell4 DAMAGE: heart silhouette with a jagged crack down its center, matching prior HUD.

ROW2:
cell5 RANGE: exactly TWO identical small FRONT-FACING SQUARE TILE symbols, left and right, with a horizontal DOUBLE-HEADED ARROW BETWEEN them. Both tiles must use the EXACT SAME filled square tile geometry/stroke as AREA's center tile in cell6, merely translated left/right. Do NOT rotate them as diamonds, do NOT draw isometric tiles, no angle or perspective. "[SQUARE] <--> [SQUARE]" concept, all pale glyphs, no literal brackets/text. Center the entire wide icon inside its same square192x192 keyline. Ensure the two tiles and both arrowheads are readable.
cell6 AREA: ONE FRONT-FACING FILLED SQUARE TILE at center and FOUR short arrows extending straight UP/DOWN/LEFT/RIGHT, arrowheads pointing OUTWARD. This center tile is the canonical tile geometry that must also be used twice in RANGE. No five-tile plus and no diamond/isometric tile.
cell7 MOVE: the prior simple side-profile boot.
cell8 ATTACK: the prior SINGLE diagonal sword, hilt lower-left and point upper-right, no crosshair.

ROW3:
cell9 SKILL: the prior simple flame silhouette.
cell10 EQUIPMENT USE: a simple compact gear/cog, readable and understated.
cell11 CRAFT: the prior diagonal hammer.
cell12 WAIT: the prior hourglass, with two horizontal end bars and pinched center. Not a stopwatch or pause symbol.

ROW4:
cell13 MATERIAL: the existing crafting cube, three clean visible faces, minimal linework.
cell14 BASE: a simple low crenellated castle/base silhouette matching the HUD team-base symbol.
cell15 INVENTORY: a small simple handled bag outline matching the HUD inventory symbol.
cell16 CLOSE: simple diagonal X strokes, matching stroke weight of others.

OUTPUT REQUIREMENTS: 1024x1024 square image, transparent background, evenly aligned4x4cells, ALL icons within same192x192 keyline and equal256x256 extraction cells. No accompanying labels or boxes. The default viewing UI may add its own backing; do not draw a backing into the image.
```

## 아이콘 시트 미리보기

```text
Use case: icon atlas preview compositing. The attached image is the EDIT TARGET: a4x4transparent icon sprite sheet. Preserve ALL16 icon shapes, their exact positions, sizes, proportions and spacing, and the SQUARE1254x1254canvas. Make only a clean DARK NAVY OPAQUE BACKGROUND behind the icons (#0C1720) so their pale shapes are easy to review. Remove any faint background speckles/fringes caused by nearlytransparent pixels; the empty background must be perfectly uniform darknavy. Do not redesign, reinterpret or move the icons. Do not add lighting, gradients, drop shadows, texture, gridlines, labels, numbers, frames or captions. Preserve the exact4column4rowiconorder: gem,3stackedrightarrows,stopwatch,crackedheart / squaretilesrange,squaretile4arrows,boot,sword / flame,gear,hammer,hourglass / cube,castle,bag,closeX. This is only an opaque preview of the original transparent extraction sheet, so the icon art must remain faithful.
```

## 선택 상태 편집

```text
Use case: precise UI icon edit, TURNZERO v5. Image1 is the EDIT TARGET (v4 selected screenshot). Image2 is the CANONICAL ICON ATLAS reference only, not a canvas to paste into the HUD. Use its shapes ignoring background/alpha artifacts.
Preserve image1's full1672x94116:9composition, battlefield, characters, text, rosters, portrait selection borders, all panels' sizes/positions and contents, timer/AP values, inventory and ready button. Make only requested icon refinements and normalize icons to SQUARE source/display containers.

A. AP SIMPLIFICATION: Replace AP icon in the top-left stat cell and all25main-window AP gem pips and the amber reserved marker next to8 with the SIMPLE DIAMOND CRYSTAL in atlas row1col1. Four pointed outer vertices, at mostONE interior facet line, minimal flat silhouette. No multi-faceted tall hexagons or complex gem detail. Stat glyph palegray; main6availablecyan,8reservedamber,11emptydarkgray. Identical shape regardless of color. Exact5x5pattern CCCCC/CAAAA/AAAAD/DDDDD/DDDDD. Keep big6AP and8|14/25 and all layouts unchanged. Materialcube in inventory/craft cost remains cube, not gem.

B. PHASE: Replace the old curved-route icon in TOP MIDDLE stat cell with atlas row1col2: THREE RIGHT-POINTING ARROWS, stacked diagonally down-right like three ascending stages: top shifted left,middle centered,bottom shifted right. Monochrome palegray separated arrows; same stroke/weight as all HUD icons. NO old winding line/checkpoints, NO green/yellow/red colors, NO little1/2/3numerals inside icon. Actualphasevalue3remains next to icon outside it.

C. RANGE TILES: Replace the TWO ROTATED DIAMOND tiles in lower-middle stat icon with TWO FRONT-FACING FILLED SQUARE TILES, exactly same little square tile silhouette and corner treatment as the center tile in AREA icon to its right. A horizontal doubleheaded arrow connects the two square tiles. Use atlas row2col1 for RANGE and row2col2 for AREA. Range "[front square] <--> [front square]" shape, not diamond/isometric/perspective. Area stays one FRONT SQUARE plus four outward-pointing up/down/left/right arrows. Same tilegeometry in both. Number2rangeand1areaunchanged.

D. SQUARE ICON NORMALIZATION: All six stat glyphs must be centered inside identical32x32SQUARE icon containers, with equal optical padding; numbers are outside their containers in their existing aligned positions. NO glyph extends beyond its32x32icon slot, including the wide two-tile RANGE glyph (scale whole glyph proportionally and center inside its square, never stretch). Command glyphs also use32x32source squares; smaller roster/world badges and resource pips reuse proportionally reduced versions with square source frames. Do NOT draw container boxes into stat grid; square bounds are an export/layout convention, not visible frames. Keep 3columns2rows, numbers only: simplegem4 / stacked3arrows3 / stopwatch1; crackedheart6 / squaretilesrange2 / squaretileoutwardarrows1. Stopwatcheart/sword/boot/flame/hammer/hourglass remain approved shapes.

Preserve: W sword2AP, Qboot2AP, Eflame4AP, Rhammercraftmaterialcube1,Thourglass0AP; all own order badges uniform palegrayinroundedgrayboxes, flame4AP/boot2AP/sword2AP/hourglassonly/hourglassonly; enemyallgrayportraitborders, selectedown1cyan, nolegend/names; inline2x4inventorycube2plus7empty; Esc目标hint existing Korean 'Esc 목표 지정 취소'. No new labels/buttons/features.
Tiny caption 'UI CONCEPT / 선택 상태 · v5'. Everything elseunchanged.
```

## 작은 아이콘 보정

```text
Use case: tiny precise HUD icon correction. Image1 is the EDIT TARGET, TURNZEROv5selected screenshot. Image2 is the canonical4x4icon sheet (shape reference only). Preserve EVERYTHING in image1, including all panel bounds, text, all AP diamonds/colors/counts/arrangement, roster, battlefield and composition. Correct ONLY TWO small glyphs in the6-cellBREACHstat table:
1. TOP MIDDLE PHASE glyph (value3): match image2 row1col2 EXACTLY. THREE right-pointing arrows arranged as staircase down-right. EACH of the THREE arrowheads points RIGHT ONLY. Each left tail is FLAT/VERTICAL, not pointed. The first/top arrow MUST NOT be double-headed. It has NO left-pointing arrowhead. Left flat tail, rectangular shaft, single right-pointing triangular tip. Repeat this at top-left,middle-center,bottom-right, with narrow dark separation. NO arrows pointing left, NO curve route. Keep its32x32square icon box and the unchanged3value outside.
2. LOWER MIDDLE RANGE glyph (value2): match image2 row2col1 EXACTLY. Front-facing filled square tile at left, same square tile at right, and a DOUBLE-HEADED horizontal arrow BETWEEN them: one head points LEFT toward lefttile, one head points RIGHT toward righttile. Both arrowheads must be visible, with a small dark gap to each tile. Not a single-headed arrow. Keep two square tiles FRONT-FACING and identical to AREA's center square; no diamonds or isometric perspective. Keep whole glyph inside32x32square with proportional scaling, unchanged value2outside.
Do not alter any other pixel region. Gem4,stopwatch1,crackedheart6,area4outwardarrows1 remain, no new labels or highlights. All other16:9HUD/world content identical.
```

## 선택 해제 상태 편집

```text
Use case: narrow UI state edit. The attached TURNZEROv5selected screenshot is the EDIT TARGET. Keep EVERY shared element in exactly the same place,size,style and content, especially the main bottom-right window. Only derive the UNSELECTED STATE:
1 Remove whole upper-right conditional character/actions/BREACHpanel, fill with matching navy scene background.
2 Own roster portrait1 cyanborder -> sameGRAY as other4portraits. No selected borders anywhere.
3 Remove extra cyanselectionglow around friendly1 on board, retaining its regularcyanteam pedestal and number1.
4 Remove amberrange/targettileoverlaysnear friendly1.
5 Remove bottom-center Esc目标hint 'Esc 목표 지정 취소' and frame.
6 Change tiny caption to 'UI CONCEPT / 선택 해제 · v5'.
KEEP: samefull1672x941composition/camera/battlefield/fog/characters andghost2clock2T; all5friendlies,onecurrentenemy1. Mainwindow SAMEouterx/y/w/h, stays compact atbottom-rightanddoesnotmoveup. Same largecyan6AP,5x5SIMPLE DIAMOND APcrystals (CCCCC/CAAAA/AAAAD/DDDDD/DDDDD),amberdiamond8|14/25,TURN04 행동준비00:18,2x4inventorycube2plus7empty,준비완료Enterbutton. No complex multifaceted gems orsquarepips. Enemyallgrayportraitborders,no names/legend;ownallgrayportraitborders,HPs14/14,7/7,10/10,9/9,6/6,keynumbers1–5. Sameuniformpalegray roundedorderbadges(flame4AP,boot2AP,sword2AP,hourglassalone,hourglassalone) inrosterandfloatingworld; keep themallunchanged. No checkmarks,yellowbadgeicons,waitAPtext,newcontrols,placeholderpanel orhelpertext.
```

