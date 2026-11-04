# TurnZero UI 시안 v2

- 제작 방식: 내장 ImageGen 이미지 편집
- 목적: 사용자 피드백을 반영한 구현 전 UI 시안. 게임 코드와 기획 문서는 변경하지 않는다.
- 결과: turnzero-ui-selected-v2.png / turnzero-ui-unselected-v2.png
- 입력: 기존 선택 상태/선택 해제 상태 시안

## 반영한 동작 기준

- 상대 로스터: 캐릭터 이름과 관측 범례를 제거하고 초상화/관측 배지/HP만 남긴다.
- 아군 로스터: 체크, 행동 단축키 문자, 설명을 제거하고 현재 예약 행동의 통일된 아이콘과 AP 비용만 표시한다.
- 기본 행동은 대기 0 AP이며 모래시계 아이콘을 사용한다.
- 이동/공격/스킬/대기 아이콘은 명령 버튼, 로스터, 전장 예약 표시에서 통일한다.
- R: 미장착 상태에서는 장비 제작. 장착 상태에서는 장비 사용. 제작 목록은 해당 행동 설명 영역에서 제공한다.
- 제작은 재료 1개이며 AP나 턴 행동을 소비하지 않는다. 이미지에는 미장착 상태의 R 제작을 표시한다.
- 행동 설명: 2열로 주요 스펙과 아이콘을 정렬하고 아래에 설명문을 둔다. 별도 장비 제작 섹션은 제거한다.
- T: 현재 예약을 대기 0 AP로 변경한다.
- Esc: 목표 타일 지정과 사거리/범위 미리보기만 종료한다. 마지막 유효 예약은 유지한다.
- AP 표기 예: 사용 가능 6(청록), 예약 8(호박색), 보유/상한 14/25. 25칸은 청록6+호박8+빈칸11.
- 인벤토리: 메인 창 안의 2행×4열 슬롯에 아이콘과 개수를 직접 표시한다. 예시 재료2개와 빈칸7개이며 미정 아이템은 추가하지 않는다.
- 선택 해제 시 상세/명령 패널을 숨기고 예약과 메인 UI는 유지한다.

## 선택 상태 편집 프롬프트

```text
Use case: ui-mockup edit. Revise the attached TURNZERO UI screenshot according to explicit user feedback. Image 1 is the EDIT TARGET. Preserve the battlefield, camera, low-poly characters, cyan player team/coral opponent, fog of war, ghost enemy clock2T, restrained navy panels and readable Korean typography. Preserve full 16:9 composition. This is version 2 of the same in-game HUD, not a new game. Only revise HUDs and small in-world order glyphs. Keep exactly five roster portraits per team, five friendly units, currently visible enemy1 and last-observed ghost enemy2. Leave the battlefield center open.

MANDATORY CHANGES APPLICABLE TO BOTH STATES:

1. OPPONENT ROSTER, TOP LEFT: Remove ALL five character names (Vanguard, Shade, Pyre, Binder, Deadeye) above the portraits. Remove the ENTIRE explanatory legend column at the right ('현재 관측', '마지막 관측', '미관측' and its legend icons). Shrink the panel around the remaining base section and five portraits; no empty space where legend was. Keep only red base icon, '상대', HP18/30, base clock2T전, and five portraits with HP bars/numbers10/14,5/7,?,?,? and their existing eye/clock/crossed-eye small badges. Names and legend must be completely absent.

2. OWN ROSTER, BOTTOM LEFT: Remove the entire right-hand explanation area: '예약3/5', default-wait explanatory text and '클릭 선택 · 더블클릭 중심 이동'. Shrink the panel to fit the base section plus exactly five small portraits. Retain own base icon, '내 팀',30/30 and portrait HPs14/14,7/7,10/10,9/9,6/6, plus keyboard numbers1–5 on portraits.
Completely replace the bottom order display under EACH portrait with ONLY its current action icon and a numeric AP cost:
portrait1 = FLAME icon + '4 AP';
portrait2 = BOOT icon + '2 AP';
portrait3 = CROSSHAIR icon + '2 AP';
portrait4 = HOURGLASS icon + '0 AP';
portrait5 = HOURGLASS icon + '0 AP'.
Do not put Q/W/E letters, check marks, ticks, dashes or explanatory sentences on the roster. It must be five compact 'ICON + NUMBER AP' groups. Use exactly the SAME boot/crosshair/flame/hourglass icon shapes as the corresponding command buttons. In particular MOVEMENT MUST BE A BOOT, never an arrow. Wait is the default action; portraits4 and5 must have hourglass0AP, not blank. Slightly widen portrait cells if necessary to fit icons and cost cleanly, but do not enlarge the whole roster into a sidebar.

3. WORLD ORDER BADGES: Remove EVERY check mark/tick from all friendly floating order badges. Replace movement arrow above friendly2 with the SAME BOOT glyph used in command/roster. Show flame4 over friendly1, boot2 over friendly2, crosshair2 over friendly3, and tiny subtle hourglass0 badges over friendlies4 and5. These are reserved orders, not check-confirmations. Do not add enemy order badges.

4. COMPACT MAIN DOCK, BOTTOM RIGHT: Keep timer/turn/AP/direct inventory/ready as ONE grouped panel aligned to right and bottom. Remove every AP explanation word and legend ('사용 가능 AP', '보유', '상한', '예약', '사용 가능', '빈 칸'), remove legend swatches and their labels. Leave ONLY a large cyan '6 AP', a smaller amber pip/reservation symbol followed by '8', a muted '14/25', plus the 25-square resource grid. No prose in AP section.
Grid MUST be exactly 5 rows x5 columns, with6 cyan available,8amber reserved,11dark:
row1 CYAN CYAN CYAN CYAN CYAN
row2 CYAN AMBER AMBER AMBER AMBER
row3 AMBER AMBER AMBER AMBER DARK
row4 DARK DARK DARK DARK DARK
row5 DARK DARK DARK DARK DARK.
No legend text; colors and numbers convey AP. Keep 'TURN 04', compact '행동 준비', countdown00:18 and utilitygear/help icons.

5. DIRECT RPG INVENTORY: Remove the material text row, '인벤토리' bag button, and global '제작' button completely. In that space show an actual inline inventory grid with SQUARE bordered item slots, TWO rows of FOUR slots (8 slots total), at least48px each so they are genuine squares. First slot contains the existing silver/cyan crafting MATERIAL CUBE icon with count '2' at its bottom-right. The other7 slots are empty dark squares, no fake items or labels. No inventory window button, no secondary inventory window, no global crafting button. One subtle small bag glyph at the grid edge is acceptable; no explanations or item names. Make the panel tall enough for square slots without obscuring board center. Do not invent potions, gems, consumables, gold or stockpiled equipment; only the existing material2 exists.
Remove the line '예약3/5 · 미지정2명대기' from main dock; every roster icon already communicates the plan. At panel bottom keep the big cyan '준비 완료' button with Enter keycap.

6. COMMAND SEMANTICS: Wait button T replaces the current reserved order with WAIT0AP, releasing that order's AP budget. Esc ONLY exits target-tile selection / range preview and preserves the last reserved order. NEVER show '예약 취소 Esc' or any cancel-order button. No check marks anywhere. Closing character selection preserves all reserved orders.

DESIGN: concise labels, clean spacing, legible Korean. No new developer controls. Same established icon set everywhere. Team roster strips significantly shorter after removing explanations. Main dock uses images/numbers/symbols, not explanatory prose.
SELECTED / TARGETING STATE:
Keep friendly1 VANGUARD selected (cyan outline on own portrait1 and selection ring on board). Only this selected screenshot has a conditional action panel directly above main dock, with same right-edge alignment and about16px gap. Header: portrait, '#1 VANGUARD', HP14/14 and close×, compact amber current-order indicator flame4AP. Keep exactly five command buttons in one row:
Q BOOT '이동' '2 AP'
W CROSSHAIR '공격' '2 AP'
E FLAME '스킬' '4 AP' highlighted amber
R HAMMER '제작' small MATERIAL-CUBE '1' (enabled, since this character has no equipment).
T HOURGLASS '대기' '0 AP'.
R is context-sensitive: no equipped item -> craft; equipped item -> use equipment. In THIS view no item is equipped so R MUST visibly say '제작', show a hammer, be active, and show material1, NOT AP1. Do not draw a separate '장비 없음 / 제작장착' section or crafting footer.

EXPANDED ACTION DESCRIPTION uses ALL vertical space previously occupied by the old separate equipment crafting footer. This is one unified generous info area directly below the action buttons. Title 'BREACH'. Under title, make a neat TWO-COLUMN grid with aligned icons, short labels and values, 3 rows:
row1: impact/sword glyph '피해 6' | target glyph '사거리 2'
row2: tile-grid glyph '범위 1' | lightning glyph 'AP 4'
row3: circular-arrow glyph '쿨다운 1턴' | stacked-layer glyph '페이즈 3'.
Icons and short labels must be aligned in consistent columns, generous spacing; don't cram into prose. Below the 2-column stats, a divider and a readable two-line Korean description:
'선택한 타일의 좁은 범위를 강하게 공격합니다.'
'이동 이후 공격 페이즈에 실행됩니다.'
This paragraph should have enough space and be the visual priority for understanding skills and equipment. No generic 'choose an action' helper. No separate equipment section. No cancel-reservation button.
Show a subtle amber diamond-shaped2-tile skill range on the battlefield around selected1 and a small stronger target-area highlight. Bottom-center targeting hint ONLY 'Esc 목표 지정 취소', very small nonblocking, indicating Escape exits aiming without erasing stored order. If a small skill preview tag exists, only flame icon and4AP, not check mark. Top-right caption 'UI CONCEPT / 선택 상태 · v2'.
```

## 선택 해제 상태 편집 프롬프트

```text
Use case: ui-mockup edit. Revise the attached TURNZERO UI screenshot according to explicit user feedback. Image 1 is the EDIT TARGET. Preserve the battlefield, camera, low-poly characters, cyan player team/coral opponent, fog of war, ghost enemy clock2T, restrained navy panels and readable Korean typography. Preserve full 16:9 composition. This is version 2 of the same in-game HUD, not a new game. Only revise HUDs and small in-world order glyphs. Keep exactly five roster portraits per team, five friendly units, currently visible enemy1 and last-observed ghost enemy2. Leave the battlefield center open.

MANDATORY CHANGES APPLICABLE TO BOTH STATES:

1. OPPONENT ROSTER, TOP LEFT: Remove ALL five character names (Vanguard, Shade, Pyre, Binder, Deadeye) above the portraits. Remove the ENTIRE explanatory legend column at the right ('현재 관측', '마지막 관측', '미관측' and its legend icons). Shrink the panel around the remaining base section and five portraits; no empty space where legend was. Keep only red base icon, '상대', HP18/30, base clock2T전, and five portraits with HP bars/numbers10/14,5/7,?,?,? and their existing eye/clock/crossed-eye small badges. Names and legend must be completely absent.

2. OWN ROSTER, BOTTOM LEFT: Remove the entire right-hand explanation area: '예약3/5', default-wait explanatory text and '클릭 선택 · 더블클릭 중심 이동'. Shrink the panel to fit the base section plus exactly five small portraits. Retain own base icon, '내 팀',30/30 and portrait HPs14/14,7/7,10/10,9/9,6/6, plus keyboard numbers1–5 on portraits.
Completely replace the bottom order display under EACH portrait with ONLY its current action icon and a numeric AP cost:
portrait1 = FLAME icon + '4 AP';
portrait2 = BOOT icon + '2 AP';
portrait3 = CROSSHAIR icon + '2 AP';
portrait4 = HOURGLASS icon + '0 AP';
portrait5 = HOURGLASS icon + '0 AP'.
Do not put Q/W/E letters, check marks, ticks, dashes or explanatory sentences on the roster. It must be five compact 'ICON + NUMBER AP' groups. Use exactly the SAME boot/crosshair/flame/hourglass icon shapes as the corresponding command buttons. In particular MOVEMENT MUST BE A BOOT, never an arrow. Wait is the default action; portraits4 and5 must have hourglass0AP, not blank. Slightly widen portrait cells if necessary to fit icons and cost cleanly, but do not enlarge the whole roster into a sidebar.

3. WORLD ORDER BADGES: Remove EVERY check mark/tick from all friendly floating order badges. Replace movement arrow above friendly2 with the SAME BOOT glyph used in command/roster. Show flame4 over friendly1, boot2 over friendly2, crosshair2 over friendly3, and tiny subtle hourglass0 badges over friendlies4 and5. These are reserved orders, not check-confirmations. Do not add enemy order badges.

4. COMPACT MAIN DOCK, BOTTOM RIGHT: Keep timer/turn/AP/direct inventory/ready as ONE grouped panel aligned to right and bottom. Remove every AP explanation word and legend ('사용 가능 AP', '보유', '상한', '예약', '사용 가능', '빈 칸'), remove legend swatches and their labels. Leave ONLY a large cyan '6 AP', a smaller amber pip/reservation symbol followed by '8', a muted '14/25', plus the 25-square resource grid. No prose in AP section.
Grid MUST be exactly 5 rows x5 columns, with6 cyan available,8amber reserved,11dark:
row1 CYAN CYAN CYAN CYAN CYAN
row2 CYAN AMBER AMBER AMBER AMBER
row3 AMBER AMBER AMBER AMBER DARK
row4 DARK DARK DARK DARK DARK
row5 DARK DARK DARK DARK DARK.
No legend text; colors and numbers convey AP. Keep 'TURN 04', compact '행동 준비', countdown00:18 and utilitygear/help icons.

5. DIRECT RPG INVENTORY: Remove the material text row, '인벤토리' bag button, and global '제작' button completely. In that space show an actual inline inventory grid with SQUARE bordered item slots, TWO rows of FOUR slots (8 slots total), at least48px each so they are genuine squares. First slot contains the existing silver/cyan crafting MATERIAL CUBE icon with count '2' at its bottom-right. The other7 slots are empty dark squares, no fake items or labels. No inventory window button, no secondary inventory window, no global crafting button. One subtle small bag glyph at the grid edge is acceptable; no explanations or item names. Make the panel tall enough for square slots without obscuring board center. Do not invent potions, gems, consumables, gold or stockpiled equipment; only the existing material2 exists.
Remove the line '예약3/5 · 미지정2명대기' from main dock; every roster icon already communicates the plan. At panel bottom keep the big cyan '준비 완료' button with Enter keycap.

6. COMMAND SEMANTICS: Wait button T replaces the current reserved order with WAIT0AP, releasing that order's AP budget. Esc ONLY exits target-tile selection / range preview and preserves the last reserved order. NEVER show '예약 취소 Esc' or any cancel-order button. No check marks anywhere. Closing character selection preserves all reserved orders.

DESIGN: concise labels, clean spacing, legible Korean. No new developer controls. Same established icon set everywhere. Team roster strips significantly shorter after removing explanations. Main dock uses images/numbers/symbols, not explanatory prose.
UNSELECTED STATE:
There is NO selected character. No selected portrait outline, no extra glowing board selection ring, no conditional character/action/details panel anywhere, no target/range tile highlights, no targeting instruction or QWERT shortcut bar. All FIVE own portraits and all five prepared/default-wait actions remain visible exactly as specified: flame4AP,boot2AP,crosshair2AP,hourglass0AP,hourglass0AP. Main dock still shows6AP,amber8,14/25,correct25pips,inventorymaterial2+7empty square slots,TURN04/00:18,ready. Leave right-middle area open. Top right caption 'UI CONCEPT / 선택 해제 · v2'.
```

