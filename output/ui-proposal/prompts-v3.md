# TurnZero UI 시안 v3

- 제작 방식: 내장 ImageGen 이미지 편집
- 목적: 사용자 피드백을 반영한 구현 전 시안. 게임 코드와 기획 문서는 변경하지 않는다.
- 결과: turnzero-ui-selected-v3.png / turnzero-ui-unselected-v3.png
- 제작 순서: 선택 상태를 먼저 완성한 뒤 그 이미지를 기준으로 선택 요소만 제거해 선택 해제 상태를 만든다.

## 표시 기준

- 모든 로스터 초상화의 기본 테두리는 같은 회색이다. 관측 상태는 테두리 색을 바꾸지 않는다.
- 선택된 아군 초상화만 청록 테두리, 선택된 적 초상화만 빨강 테두리를 사용한다.
- 선택 상태 이미지에서는 아군1이 선택되어 있고 적은 선택되지 않았다. 선택 해제 이미지에서는 양측 모든 초상화 테두리가 회색이다.
- 아군 예약 행동은 같은 크기의 라운드 박스로 묶고 아이콘/수치를 같은 밝은 회색으로 표시한다.
- 이동/공격/스킬은 해당 아이콘과 AP 비용, 대기는 모래시계 아이콘만 표시한다. 대기 배지에는 0이나 AP 문구를 표시하지 않는다.
- 행동 상세는 3열×2행이다. 윗줄은 AP/페이즈/쿨다운, 아랫줄은 피해/사거리/범위다.
- 스펙 셀은 아이콘과 수치만 표시한다. 값이 없는 항목은 아이콘을 유지하고 '-'로 표시한다.
- BREACH 예시 값은 윗줄 4/3/1, 아랫줄 6/2/1이다.
- 이동 예시 값은 윗줄 2/2/1, 아랫줄 -/3/-이다.
- 범위 아이콘은 중심과 상하좌우 총5개 타일의 '+' 형태, 쿨다운 아이콘은 스톱워치다.
- 스펙 이름/설명은 PC 호버 또는 모바일 터치 툴팁으로 제공한다. 시안의 기본 상태에서는 툴팁을 닫는다.
- 메인 창은 v2 선택 상태의 작은 외곽 크기와 위치를 유지한다. AP 내부 배치는 v2 선택 해제 상태의 디자인을 적용한다.
- 선택 상태/선택 해제 상태에서 메인 창의 크기, 위치, AP 배치, 인벤토리와 준비 완료 버튼을 동일하게 유지한다.
- AP는 사용 가능6, 예약8, 보유14/상한25이고 25칸은 청록6+호박8+빈칸11이다.
- 기존 R 제작/장비 사용, T 대기 변경, Esc 목표 지정만 취소하는 기준과 직접 표시하는 인벤토리 슬롯은 유지한다.

## 선택 상태 편집 프롬프트

```text
Use case: ui-mockup edit, TURNZERO HUD v3.
INPUT IMAGE 1 is the EDIT TARGET (v2 selected-state screenshot). INPUT IMAGE 2 is ONLY the supporting reference for the AP section's INTERNAL visual layout (v2 unselected screenshot).
Preserve image1's 16:9 canvas resolution, battlefield, camera, low-poly characters, fog/ghost enemy2, all existing layout placement, own inventory contents, shared AP amounts and concise Korean aesthetic. Do not redesign the game. Apply only the following requested UI refinements.

A. PORTRAIT SELECTION FRAMES:
Enemy roster top-left: ALL FIVE portrait frames must use the EXACT SAME thin neutral gray stroke (#78838C). No red stroke on any enemy portrait, including live observed enemy1. Red HP bars and red team base icon remain. No enemy is selected in this screenshot. Red portrait border is reserved exclusively for an enemy selection state, which is not active here. Keep no character names and no explanatory legend.
Own roster bottom-left: ALL FIVE portrait frames use the same thin neutral gray stroke, EXCEPT currently selected friendly portrait1, whose frame alone is cyan. Only selection determines frame tint; live/last-seen/unknown does not tint frames. Keep keyboard numbers1–5 and HP info. Selected detail header portrait may retain its cyan border.

B. OWN RESERVED ACTION BADGES:
Replace the current bare order-icon+AP line under each own portrait with FIVE identical-size small rounded rectangle badges, one centered under each portrait. Dark navy fill, thin GRAY outline, 7px corner radius. ALL FIVE badges must use the exact SAME OFF-WHITE/PALE GRAY glyph color (#E6EBEE), and ALL numeric cost text the same pale gray. NO yellow/amber action glyphs in roster. NO mixed gray/yellow icons. Badge meanings:
1: existing FLAME icon + '4 AP'
2: existing BOOT icon + '2 AP'
3: existing CROSSHAIR icon + '2 AP'
4: existing HOURGLASS icon ALONE, centered. NO '0', NO 'AP'.
5: existing HOURGLASS icon ALONE, centered. NO '0', NO 'AP'.
Use the same actual icon shapes as the command buttons: boot is not an arrow, crosshair is not a sword, flame is the existing skill glyph, hourglass is wait. Keep all five rounded badges the same dimensions, including wait badges. No checks/ticks or Q/W/E letters in roster badges. Do not add explanatory text.
For consistency, the five floating in-world reserved order badges should also use one uniform pale-gray glyph/text style and gray rounded borders; waits show only hourglass, no 0AP. Selected targeting tile/range stays amber, selected skill action button remains amber. This current-action-button highlight is separate from the neutral reserved-order badges.

C. ACTION SPECS: EXACTLY THREE COLUMNS, TWO ROWS, ICONS + VALUES ONLY.
Keep conditional selected-character panel, five action buttons and BREACH description. Completely replace the current labeled two-column/three-row stat table with SIX equally spaced cells arranged in three columns and two rows. Align icons and values in columns with generous padding. Inside these six cells, NO labels, NO words, NO units, NO 'AP', NO '턴', just the icon and one number.
Exact top row left-to-right (common specs):
  LIGHTNING glyph + '4' | STACKED LAYERS glyph + '3' | STOPWATCH glyph + '1'
This means AP4, phase3, cooldown1, but do NOT write those meanings inside the table.
Exact bottom row left-to-right (action-dependent specs):
  SWORD/DAMAGE glyph + '6' | CROSSHAIR/RANGE glyph + '2' | FIVE-TILE-PLUS/AREA glyph + '1'.
Area icon MUST consist of EXACTLY FIVE separate equal little square tiles arranged as a PLUS: one CENTER square with one square directly above, below, left, right. Shape layout is 1 tile top,3 tiles middle,1 tile bottom. NO 2x3 grid and NO filled single solid mathematical plus.
Cooldown icon MUST be a clear stopwatch or clock with round face, short hands and little top knob, NOT a circular arrow, NOT an hourglass (hourglass is already wait).
No labels such as 피해/사거리/범위/쿨다운/페이즈 in this stat grid. Keep the title 'BREACH' above grid. Keep the two-line paragraph below it:
'선택한 타일의 좁은 범위를 강하게 공격합니다.'
'이동 이후 공격 페이즈에 실행됩니다.'
Stat meanings will be tooltips on desktop hover/mobile tap; default tooltips are CLOSED in this screenshot. For actions without a numeric spec, the cell would show '-' next to its icon; however selected BREACH has all six numeric specs, so use the values specified above.
Keep the R button active hammer '제작', cost material-cube1 (not1AP), Q move2AP W attack2AP E skill4AP T wait0AP in the COMMAND BUTTONS. Only roster/world wait badges omit0AP. No separate craft section. No cancel-reservation Esc button. Keep the bottom hint 'Esc 목표 지정 취소'.

D. MAIN DOCK: SAME FIXED BOUNDS AS IMAGE1, AP STYLE FROM IMAGE2.
THIS IS CRITICAL: Keep image1's main bottom-right panel outer x/y/width/height EXACTLY unchanged (approximately x1220,y490,width432,height395 on the supplied1672x941 image). Do NOT use image2's larger/taller main panel. This compact size leaves space for the conditional panel above. Timer header, slot inventory and ready button remain inside the SAME rectangle and at their original placements. Keep the entire top character panel's original size and position and gap to main dock.
Only replace the INTERNAL AP layout to match image2's unselected visual design: LARGE cyan '6 AP' left; 25 resource pips at upper right; below the large number, a small AMBER ROUNDED SQUARE followed by '8', a subtle vertical separator, then muted '14/25' on the SAME BASELINE. Remove image1's amber diamond beside6AP and the old vertically stacked8/14/25 layout. No AP legend or explanatory labels. The AP section must fit in the original compact panel, do not enlarge panel to accommodate it.
Exactly25pips,5rows5columns:
row1 C C C C C
row2 C A A A A
row3 A A A A D
row4 D D D D D
row5 D D D D D.
C=cyan,A=amber,D=dark. Thus6cyan+8amber+11dark, matching6AP,8reserved,14/25held/cap.
Keep TURN04 행동준비00:18, tiny gear/help, inline2x4square inventory slots with materialcube count2 only in first and7empty, big cyan준비완료/Enter at bottom. Do not add text or buttons.

E. Top-right tiny caption 'UI CONCEPT / 선택 상태 · v3'. No other annotations. Preserve everything else. Main priorities: consistent portrait border rules, uniform gray rounded order badges, correct 3x2 icon-only stat grid with5-tile-plus and stopwatch, compact fixed main window using reference2 AP arrangement.
```

## 선택 해제 상태 편집 프롬프트

```text
Use case: precise ui-mockup edit. The single attached TURNZERO v3 screenshot is the EDIT TARGET. Make an UNSELECTED STATE of precisely this same UI. This is a narrow edit. Preserve the entire image resolution/aspect ratio and preserve EVERY shared UI element's geometry, sizes, colors, typography, placement, content and spacing. In particular, the bottom-right MAIN WINDOW MUST REMAIN PIXEL-IDENTICAL in appearance, at exactly the same x,y,width,height as the input, with the exact same internal AP layout. Do NOT recompose or enlarge it.

ONLY perform these changes:
1. Remove the ENTIRE top-right conditional character-details/actions/BREACH panel, including its outer border. Fill only that vacated rectangle with the natural same navy scene background, matching the surroundings. Leave the 'TURNZERO' brand at top-right.
2. In bottom-left own roster, change ONLY portrait1's bright CYAN selection border to the same thin GRAY border as own portraits2–5. Preserve the portrait image and all five rounded order badges below it.
3. Remove the extra cyan glowing SELECTION ring around friendly1 on the battlefield, retaining the normal cyan team base and number1.
4. Remove only the amber targeting RANGE/AREA tile overlays near friendly1, revealing the original slate tiles underneath. Keep the existing reserved action badge above friendly1 (white flame '4 AP').
5. Remove the small bottom-center 'Esc 목표 지정 취소' targeting hint and its border; reveal scene background beneath.
6. Change only the tiny top-right caption from 'UI CONCEPT / 선택 상태 · v3' to 'UI CONCEPT / 선택 해제 · v3'.

EVERYTHING ELSE MUST REMAIN AS IN INPUT. Specifically:
- Main window outer rectangle stays approximately x1220,y490,width432,height395 on1672x941 canvas. Same border/top/bottom, exact same compact dimensions as selected state. It NEVER moves up after hiding character selection.
- Main window AP design stays the SAME: large cyan6AP LEFT,25pips RIGHT, small amber rounded-square8 then vertical separator then14/25 on one horizontal baseline under6AP. Same 5x5pip colors: CCCCC / CAAAA / AAAAD / DDDDD / DDDDD. C=cyan A=amber D=dark. Do not change this design or scale.6available8reserved14held25cap.
- Same TURN04 행동준비00:18 header, same two-row FOUR-column inline item-slot inventory, materialcube quantity2 in first slot and7empty slots, same cyan준비완료/Enter button. No extra labels/buttons.
- Top-left enemy roster stays same dimensions and all FIVE portrait borders GRAY. No red portrait borders because no enemy is selected. Red HP bars/base icon stay. No names/legend.
- Own roster ALL FIVE portraits now GRAY, since nothing is selected. Keep key numbers1–5 and HPs.
- All five own order badges remain rounded dark boxes with the SAME uniform PALE GRAY icons/text: flame4AP,BOOT2AP,crosshair2AP,hourglass ALONE,hourglass ALONE. Wait badges have NO0AP, NO0, NO words, centered hourglass only.
- The same white/gray world reserved-order badges remain: flame4AP,boot2AP,crosshair2AP,hourglass,hourglass. No yellow glyphs, no check marks.
- Keep exactly five friendly units, one visible enemy1 and ghost enemy2clock2T at the same positions. Keep battlefield/camera/light/fog/portraits unchanged.
No redraw of shared HUD components. No replacement placeholder panel. No QWERT shortcut bar. Clean screenshot, no explanatory annotations.
```

