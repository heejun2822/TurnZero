# TurnZero 인게임 UI 제안 — 생성 기록

- 제작: 내장 ImageGen 도구
- 목적: 구현 전 PC 가로 화면 레이아웃 시안
- 기준: Project/DevelopmentPlan.md, Project/LocalPlaytest.md, 현재 LocalHudBuilder/LocalHudLayout/LocalRosterCard/LocalApPanel/LocalSelectionView/LocalActionButtonsView 구현
- 결과: turnzero-ui-selected.png, turnzero-ui-unselected.png
- 배경과 초상화는 레이아웃을 설명하기 위한 컨셉 표현이다.
- 선택 해제는 예약을 유지한다. 적 선택은 정보 확인만 제공하고, 사망한 아군 선택은 부활 명령을 제공한다.
- 현재 구현의 Esc는 대기/예약 취소이므로, 패널 닫기 ×와 예약 취소를 구분한다.
- 초기 시안에서 각 최종 상태로 편집했으며, 선택 상태의 AP 칸 하나를 마지막으로 보정했다.

## 최초 생성 프롬프트

```text
Use case: ui-mockup.
Create a polished, believable full-screen 16:9 PC in-game HUD design proposal for the existing Unity tactical game TURNZERO. This is a proposed UI, not a claim to be an actual game screenshot. Render a crisp high resolution landscape screenshot, target 1920x1080 or larger with same ratio. No monitor, device, Unity Editor chrome, website or presentation frame. Design is restrained, readable, minimal: matte translucent dark navy panels #0C1720, thin slate edges, ivory text, cyan #26D1BF for friendly/usable resources, amber #F5B352 for reserved resources, coral red for enemies. Compact square corners with subtle 6px rounding, tiny elegant line icons, clear Korean UI typesetting with English character/skill names and keyboard hints. No ornate fantasy borders. UI text must be sharp and readable.

Game backdrop grounded in the implemented game: a modest low-poly 3D tabletop tactical battlefield made from a rectangular orthogonal 12-column by 20-row slate tile grid, seen from above at a slight angle (about 56 degrees) with the player's half at the bottom and opponent half at the top, board long axis runs vertically. Bottom 8 rows are friendly, middle 4 rows neutral, top 8 enemy; subtle boundary lines only. Board centered around x=900 and fully comfortable in the open left 78% of screen; show generous clear space. Five small friendly low-poly fighters with small numbered cyan bases, simple armored guardian, hooded scout, fire ranger, support, marksman. Own cyan low-poly base building near lower edge. A couple of currently observed opponents with red numbered bases near center. Upper enemy area has dark fog of war and previously explored gray tiles; do not expose enemies in fog. No trees, walls, rocky obstacles, roads, rivers, minimap, health potion hotbar or unrelated mechanics. Visual polish from lighting and legibility, not adding content.

STATE: FRIENDLY CHARACTER #1 VANGUARD SELECTED. This is the selected-state concept. Keep more than 70% of screen visually open for the board. Only one details/action panel is visible, placed immediately ABOVE a persistent bottom-right command dock, aligned to the same right edge. Never a full-width bottom HUD, never large left/right sidebars.

LAYOUT measured in normalized 1920x1080 pixels:

1. TOP-LEFT compact enemy roster strip, x32 y28 width620 height108, dark slim floating panel. Left segment: coral base icon, nickname '상대', base HP '18/30', small clock icon and '2T 전' explicitly marks last-observed HP. Then exactly FIVE small square character portraits in one row, with thin HP bars below. Portrait identities: Vanguard, Shade, Pyre, Binder, Deadeye. Their types are always visible, even if state unknown. On portrait 1 show current observed 10/14 and open-eye badge; portrait 2 muted with 5/7 and clock badge '2T'; portraits 3,4,5 dim with '?' HP and crossed-eye badges. Absolutely no opponent orders, no opponent AP or cooldown prediction. Small strip legend '현재 관측  /  마지막 관측  /  미관측' with eye, clock, crossed-eye icons. Keep this strip small and unobtrusive.

2. BOTTOM-LEFT compact friendly roster strip x32 y922 width650 height126. Left segment cyan base silhouette icon, nickname '내 팀', '30/30' and compact HP bar. Then exactly FIVE small square portraits in one row. Each portrait has keyboard number 1–5 upper-left, HP bar and exact health below: 14/14, 7/7, 10/10, 9/9, 6/6. First selected portrait glows with a cyan rectangular outline. Small reserved order badges below respective portraits: #1 flame 'E', #2 arrow 'Q', #3 crosshair 'W', #4 dash, #5 dash. First three have small amber check marks; last two have plain neutral dash, no red alarm. A subtle caption '예약 3/5 · 미지정은 대기'. No large names/descriptions repeated five times. Roster shortcuts are 1–5. Readable tiny footer cue '클릭 선택 · 더블클릭 중심 이동'.

3. PERSISTENT MAIN DOCK x1552 y744 width336 height304. This is one unified compact bottom-right panel with all global controls:
 top row 'TURN 04' and '행동 준비' at left, large '00:18' amber countdown at right.
 middle AP area: very prominent '6' cyan with label '사용 가능 AP'; supporting text '보유 14 / 상한 25' and '예약 8' amber. A small grid with exactly 25 resource pips in 5 rows of 5: 6 cyan available + 8 amber reserved + 11 dark empty. Small legend '사용 가능' cyan, '예약' amber, '빈 칸' muted.
 below an inventory material icon cube and '제작 재료 2', with a compact bag icon button '인벤토리' and small '제작' button. Do not invent consumables or upgrade items.
 above ready button small line '예약 3/5 · 미지정 2명 대기'.
 bottom wide prominent cyan button '준비 완료' with keyboard keycap 'Enter'. This means submit own readiness, not immediate unilateral end turn.
 small utility gear and question-mark icons in dock corner only. No debug controls, no pause/resolve/vision toolbar.

4. CONDITIONAL SELECTION/ACTIONS PANEL x1516 y284 width372 height440, attached visually above main dock with 20px gap, only because Vanguard is selected. Dark panel, cyan accent line. Top row portrait, small '#1', name 'VANGUARD', HP '14/14', no-status icon and small close '×' at top right. Small subline '예약: BREACH · 4 AP' in amber.
 Action row: FIVE similarly sized rectangular icon buttons, EACH with actual large icon, Korean short label, keyboard hint at top and cost bottom. Q '이동' boot icon '2 AP'; W '공격' crosshair icon '2 AP'; E '스킬' impact/flame icon '4 AP' highlighted amber; R '장비' device icon disabled gray, tiny dash because none equipped; T '대기' hourglass icon '0 AP'. All five must be visible with legible labels. No giant repeated prose.
 Below selected skill info 'BREACH', '피해 6 · 사거리 2 · 범위 1', '페이즈 3 · 쿨다운 1턴', concise instruction '타일을 선택해 예약을 변경하세요'. This is reservation-based simultaneous resolution, do not say immediate damage. Small explicit button '예약 취소' with key hint 'Esc'.
 A tiny separate equipment row with gear icon '장비 없음' and button '제작/장착'. This equips immediately from team crafting materials; do not show cards as consumable hand.
 Keep panel within the right 20% width; do not let it cover board center.

5. On board: selected #1 cyan selection ring. Show a thin amber outlined skill area on a tile and a small contextual tag '스킬 예약 · 4 AP', unobtrusive. A couple of existing friendly order glyphs near units indicate prepared plans. No big tutorial bubbles on board. Bottom-center small transparent nonblocking one-line hint 'Q 이동   W 공격   E 스킬   R 장비   T 대기'.
 A very small title/brand 'TURNZERO' at top right and 'UI CONCEPT / 선택 상태' in muted 11px so this remains an honest proposal.

Priorities: UI placement and clean hierarchy first. Five-person rosters exactly. Exactly 5 actions. Simultaneous planning and shared AP visible. No fabricated enemy information. World is modest low-poly existing prototype aesthetic, HUD quality high. Korean spelling exact, no gibberish.
```

## 선택 상태 편집 프롬프트

```text
Use case: ui-mockup edit. The attached image is the EDIT TARGET, not just inspiration. Keep the same landscape 16:9 resolution, battlefield, camera, low-poly art, top-left enemy roster, bottom-left own roster, brand and elegant navy/cyan/amber UI style. Do not redesign or add gameplay features. Produce a final polished readable Korean game HUD recommendation image.

Make these precise corrections to the edit target:
A. Both right-hand panels are too large. Scale the persistent global bottom-right dock down to about 82% of its current width and height, keeping its right edge 18px from image edge and bottom edge 24px from bottom. It must occupy no more than 23% of screen width and about 33% height. Text remains crisp, just tighten wasted margins. Keep all the global controls together inside it, never move the timer away from this dock. All other content on left stays in its original position.
B. Fix the 5-by-5 AP resource grid so that it has EXACTLY 25 squares with EXACTLY 6 CYAN, 8 AMBER, and 11 DARK. The exact row colors, from top left reading left to right, MUST be:
row 1: CYAN CYAN CYAN CYAN CYAN
row 2: CYAN AMBER AMBER AMBER AMBER
row 3: AMBER AMBER AMBER AMBER DARK
row 4: DARK DARK DARK DARK DARK
row 5: DARK DARK DARK DARK DARK.
The labels stay '6 사용 가능 AP', '보유 14 / 상한 25', and '예약 8'. Orders remain 3/5, material quantity 2, turn 04 time 00:18, READY button '준비 완료' Enter. Never show an AP value inconsistent with the grid. Reservation: Vanguard skill4 + Shade move2 + Pyre attack2 =8.
C. Correct the fog-of-war mismatch: remove the solid currently-rendered red enemy number 2 model. In its place on that same tile, show only a faint gray last-known-position footprint/outline with a small clock icon and '2T 전'. Enemy #1 stays currently visible in red. Top roster 2 stays muted 5/7 with clock2T. Do not reveal unseen enemies.
D. Preserve precisely FIVE own characters and FIVE portraits per team. No extra units, no enemy orders. No developer toolbar.

SELECTED FINAL STATE: Friendly #1 VANGUARD remains selected, selected roster outline and ground ring retained. Shrink the conditional selection panel to match the global dock's new width, align their right edges, and position directly above the global dock with a 14px gap. This conditional panel is floating around the middle-right, never stretching to top. Retain ALL FIVE action buttons Q이동2AP, W공격2AP, E스킬4AP, R장비 disabled, T대기0AP, plus the selected name HP14/14 and close ×. Keep '예약: BREACH · 4 AP', the selected BREACH description '피해 6 · 사거리 2 · 범위 1', '페이즈 3 · 쿨다운 1턴', and '예약 취소 Esc'. Keep the row 장비 없음 and compact 제작/장착 button. World skill target marker and small amber '스킬 예약 · 4 AP' tag remain. Bottom shortcut hint remains. Top right caption 'UI CONCEPT / 선택 상태'. All foreground panels should obstruct less board than the reference.
```

## 선택 해제 상태 편집 프롬프트

```text
Use case: ui-mockup edit. The attached image is the EDIT TARGET, not just inspiration. Keep the same landscape 16:9 resolution, battlefield, camera, low-poly art, top-left enemy roster, bottom-left own roster, brand and elegant navy/cyan/amber UI style. Do not redesign or add gameplay features. Produce a final polished readable Korean game HUD recommendation image.

Make these precise corrections to the edit target:
A. Both right-hand panels are too large. Scale the persistent global bottom-right dock down to about 82% of its current width and height, keeping its right edge 18px from image edge and bottom edge 24px from bottom. It must occupy no more than 23% of screen width and about 33% height. Text remains crisp, just tighten wasted margins. Keep all the global controls together inside it, never move the timer away from this dock. All other content on left stays in its original position.
B. Fix the 5-by-5 AP resource grid so that it has EXACTLY 25 squares with EXACTLY 6 CYAN, 8 AMBER, and 11 DARK. The exact row colors, from top left reading left to right, MUST be:
row 1: CYAN CYAN CYAN CYAN CYAN
row 2: CYAN AMBER AMBER AMBER AMBER
row 3: AMBER AMBER AMBER AMBER DARK
row 4: DARK DARK DARK DARK DARK
row 5: DARK DARK DARK DARK DARK.
The labels stay '6 사용 가능 AP', '보유 14 / 상한 25', and '예약 8'. Orders remain 3/5, material quantity 2, turn 04 time 00:18, READY button '준비 완료' Enter. Never show an AP value inconsistent with the grid. Reservation: Vanguard skill4 + Shade move2 + Pyre attack2 =8.
C. Correct the fog-of-war mismatch: remove the solid currently-rendered red enemy number 2 model. In its place on that same tile, show only a faint gray last-known-position footprint/outline with a small clock icon and '2T 전'. Enemy #1 stays currently visible in red. Top roster 2 stays muted 5/7 with clock2T. Do not reveal unseen enemies.
D. Preserve precisely FIVE own characters and FIVE portraits per team. No extra units, no enemy orders. No developer toolbar.

UNSELECTED FINAL STATE: No character is selected, but ALL THREE prepared orders are retained. Remove the ENTIRE conditional character-details/action panel from upper-right; no replacement box, no 'select a character' placeholder. Remove the selected cyan outline from friendly roster portrait #1 while retaining its ordinary thin border. Remove #1's extra glowing selection ring from the board while retaining its normal cyan team base and number. Remove the amber target tile outline and its '스킬 예약 · 4 AP' target callout because this is a targeting preview; keep only the three small existing prepared-order badges over friendly units 1,2,3. Remove the bottom-center Q W E R T shortcut bar because those controls are conditional on a selection. The persistent bottom-right global dock still shows TURN04 행동준비00:18, AP6 free/8reserved/14held/max25, material2, inventory, crafting, own reservation3/5, ready button, in its new SMALLER right-bottom position. Top-left enemy and bottom-left own roster remain. Top right caption must read 'UI CONCEPT / 선택 해제'. The right-middle and right-top where details panel was must be open background, demonstrating the extra space when nothing is selected. Main control dock and rosters remain visible. No big info overlay, no action controls elsewhere. Keep every panel aligned and labels readable.
```

## 선택 상태 AP 보정 프롬프트

```text
Use case: ui-mockup precise correction. The provided image is the edit target. Preserve EVERY pixel of composition and all text, panels, world, units, resolution, colors and layout as closely as possible. Make only ONE tiny correction to the AP 5x5 pip grid inside the bottom-right main control panel: the SECOND square in the SECOND row is currently gray/dark. Recolor that one square AMBER (the exact same amber as its 3 adjacent squares to the right). Do not change any other square or element. The final grid must read these five rows: cyan cyan cyan cyan cyan / cyan amber amber amber amber / amber amber amber amber dark / dark dark dark dark dark / dark dark dark dark dark. This matches the unchanged text 6 available, 8 reserved, 14 held, 25 cap. Keep image selected state, all FIVE action buttons, Korean labels, ghost enemy2 clock2T, battlefield, compact HUD exactly unchanged. No cropping, no resizing, no added annotations.
```

