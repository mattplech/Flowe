<!-- SPDX-License-Identifier: AGPL-3.0-or-later -->

# Drag-and-drop prototype

A standalone board that checks the drag-and-drop design of [ADR 0023](../../docs/adr/0023-drag-and-drop-animation-and-virtualization.md) before any board code is written, compares `@dnd-kit/core` with `@dnd-kit/react`, and measures the virtualization threshold. It runs on 500 generated tasks in the browser, without a server.

It isn't part of the app: nothing in `web/` or `src/` uses it, and CI doesn't build it. Step 3 (the first demo) builds the board in `web/src/features/board` on what it confirms, with tests, rather than copying it.

## Contents

1. [What it covers](#what-it-covers)
2. [Running it](#running-it)
3. [Settings](#settings)
4. [Measuring](#measuring)
5. [How it works](#how-it-works)
6. [Findings](#findings)

## What it covers

- **Starting a drag** anywhere on a card: with a mouse after moving 5 px, on touch after a 250 ms long press, so a swipe still scrolls (§8.3, §13.5). With the keyboard: Space picks the focused card up, the arrow keys move it, Space drops it, Escape cancels; Enter opens the card instead (§13.6).
- **The swing** (§8.5): the dragged card tilts with its horizontal speed over the board, auto-scrolling included, capped at ±10°, and settles upright with a spring. It hangs from the point where it was grabbed, and the bottom trails behind; grabbed in its bottom half, the top trails, so the tilt goes the other way. Picked up with the keyboard, it swings from the centre of its top edge.
- **Drop positions computed from data**, so plain and virtualized columns resolve every position, on screen or off it, the same way (§14.5).
- **Making room** while dragging, settling on drop, and auto-scrolling the column under the pointer and the board at its edges.
- **Off-screen moves** (§8.5): the "Focused card to the end…" buttons move a card as automatic sorting would; it glides towards the column's edge, the column jumps, and it glides into its slot. Focus follows the card, which is highlighted.
- **Screen-reader announcements** of each position, and `aria-posinset`/`aria-setsize` on every card, virtualized or not.
- **Reduced motion** (§8.5): no swing or glide; cards jump and are highlighted.
- **Phones** (§13.5): one column per screen with scroll snapping, turned off while a card is dragged.
- **An on-screen frame meter** and a measurement script.

Not covered: live updates, sorted and filtered columns, the server, and moving columns.

## Running it

From this folder, with the Node.js version of [.nvmrc](../../.nvmrc):

```sh
npm ci
npm run dev          # http://localhost:5174, with hot reload; slow, don't measure here
npm run build        # then
npm run preview      # http://localhost:4173, the production build to measure
npm test             # the placement logic's unit tests
npm run typecheck
```

The board follows the Figma design of the project page: its columns, column headers, task cards and drop placeholder. It reuses the web app's design tokens (`web/src/shared/tokens/tokens.gen.css`), shared components (`TagList` with its "+N" fitting, `AvatarStack`) and Lucide icons, and its React Compiler set-up, so cards look like and cost what they will in the app. Those components come from `web/src/shared`, so `web/` needs its own `npm ci` first.

Cards take the design's states (hover, focused, dragging, highlighted after an off-screen move) and, in the Done column, its compact type (§8.3). The 2 px borders of the states are drawn as outlines, so a state never changes a card's size or the column's measured layout.

Where the prototype differs from the design:

- **The drop placeholder** is as tall as the dragged card, not the design's fixed 72 px, so the cards below don't jump when the card is dropped.
- **The priority palette** (both themes, ADR 0038) is defined in the prototype's stylesheet: it goes into the web app's `tokens.ts`, with its contrast test, with the board.

## Settings

The settings are in the address, so every configuration is a link; the bar at the top changes them.

| Parameter    | Values                                                                                                                                                                          | Default            |
| ------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------ |
| `lib`        | `core` (`@dnd-kit/core` 6) or `react` (`@dnd-kit/react` 0.5)                                                                                                                    | `core`             |
| `columns`    | `5x100`, `1x500`…, or a list of lengths such as `100p,400v`, where `p` forces a plain column and `v` a virtualized one                                                          | `5x100`            |
| `virtualize` | columns with more cards than this are virtualized; `none` turns virtualization off                                                                                              | `50`               |
| `plain`      | how plain columns make room: `css` (absolute positions from data with CSS transitions, as in virtualized columns) or `motion` (Motion's layout animations, as ADR 0023 decided) | `css`              |
| `grab`       | `card`: a drag starts anywhere on the card, with the same thresholds; `handle`: only on its top part, as §8.3 said before ADR 0039                                              | `card`             |
| `anchor`     | `pointer`: the dragged card swings from the point where it was grabbed; `centre`: from the centre of its top edge, or of its bottom edge when grabbed in its bottom half        | `pointer`          |
| `motion`     | `reduce` forces reduced motion                                                                                                                                                  | the system setting |

## Measuring

ADR 0023's protocol: boards of 500 tasks, as 1 × 500 and as 5 × 100; time to first render and frame times while dragging, with the target of no frame over 50 ms and a 95th percentile at frame rate. The threshold is about half the shortest plain column that misses the target.

The meter in the top bar shows the time to first render and, after each drag:

- **frames:** how many frames were drawn during the drag;
- **95% within:** the 95th percentile of frame times; about 16.7 ms is 60 frames per second, about 33 ms means every other frame was missed;
- **longest:** the longest frame, usually the one in which the card is picked up;
- **over 50 ms:** frames long enough to see as a stutter.

The line is green when the drag met the target. A drag that ends without the user letting go is labelled with the last few browser events seen before it was cancelled, such as `touchcancel` or `contextmenu`, with their times since the drag started, so its cause can be found on a device. It times the gaps between animation frames, so it works on a phone without DevTools. A 95th percentile up to 17 ms counts as frame rate: a 60 Hz frame is 16.7 ms, and frame timestamps jitter by a fraction of a millisecond.

### Desktop

```sh
npm run build
npm run measure                # every configuration, both libraries, median of three runs
npm run measure -- --quick     # one run each
npm run measure -- --lib=core  # one library
npm run measure -- --trace     # also list each long frame with the drag event before it
```

The script uses Playwright's Chromium with a 4× CPU slowdown, starts `vite preview` unless it's already running, drags a card down its column, across to the next and back, prints a table and writes `measure/results.json` (not committed). Besides the protocol's two boards it sweeps plain column lengths: each board has 500 tasks, one plain column of 25 to 300 cards and the rest virtualized, and the drag runs in the plain column.

Chromium's DevTools give the same 4× slowdown by hand: run `npm run preview`, open http://localhost:4173 in Playwright's Chromium (under `%LOCALAPPDATA%\ms-playwright\chromium-*\chrome-win64\chrome.exe` on Windows), open DevTools, and choose Performance, then the CPU throttling setting.

### Phone

**Over Wi-Fi**, the simplest way: the meter shows the results on the phone, so no debugging set-up is needed.

1. On the computer: `npm run build`, then `npx vite preview --host 0.0.0.0`, which prints a Network address such as `http://192.168.1.20:4173/`. If Windows Firewall asks, allow Node.js on private networks only.
2. On the phone, on the same Wi-Fi network, open that address in Chrome.
3. In "Settings and actions", pick the library, "Plain columns" and a board; for each board, long-press a card's top strip, drag it down the column, into the next column and back, and drop it, three times, noting the meter's line each time.
4. Stop the server (Ctrl+C) when done: while it runs, the prototype is reachable from the local network.

**Over USB**, for DevTools' Performance panel on the phone, a one-time set-up on an Android phone:

1. Settings → About phone → Software information: tap **Build number** seven times to turn on Developer options.
2. Settings → Developer options: turn on **USB debugging**.
3. Connect the phone with a USB cable that carries data, and allow debugging when the phone asks.

Then, each time:

1. `npm run build` and `npm run preview` on the computer.
2. In Chromium on the computer, open `chrome://inspect/#devices`, tick "Discover USB devices", and add the port forwarding rule `4173` → `localhost:4173` (and enable it). If the phone doesn't appear, Windows may need the phone maker's USB driver, or Android's `adb` tool.
3. On the phone, open http://localhost:4173 in Chrome, pick a configuration in the bar, and drag. The meter shows the results; for details, click **inspect** under the phone in `chrome://inspect` and record in the Performance panel. Don't use the CPU slowdown there: the phone is the slow device being measured.

## How it works

| File                                                  | What it does                                                                                                                                                                                           |
| ----------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `src/placement.ts`                                    | Pure functions: slot offsets from measured heights, the target index under a probe, keyboard moves, scrolling a slot into view. Unit-tested in `placement.test.ts`.                                    |
| `src/dragController.ts`                               | Everything about a drag that doesn't depend on the library: following the pointer, working out the target from data, the overlay's position, arrow keys, settling, off-screen moves and announcements. |
| `src/dnd/coreAdapter.tsx`, `src/dnd/reactAdapter.tsx` | What each library supplies: sensors, the start and end of a drag, auto-scrolling. Each calls only `startDrag`, `dropDrag` and `cancelDrag`.                                                            |
| `src/Column.tsx`                                      | The three ways of rendering a column, from one display list: the dragged card's slot collapsed and a placeholder at the target index.                                                                  |
| `src/Overlay.tsx`                                     | The dragged card and its swing.                                                                                                                                                                        |
| `src/dragStore.ts`, `src/boardStore.ts`               | UI-only drag state and board data in Zustand stores; columns and cards subscribe to their own parts.                                                                                                   |
| `src/stats.ts`, `measure/measure.ts`                  | The frame meter and the measurement script.                                                                                                                                                            |

- **A slot** is a card plus the gap below it, so the sum of slot heights is a card's offset. A `ResizeObserver` records every mounted slot's height; slots never mounted use the average measured height.
- **The target** under the pointer is the column under the pointer's x, and the index whose card's middle the dragged card's middle has passed, measured against the cards as displayed with the current placeholder, so it doesn't flip back and forth.
- **The dragged card's own slot** collapses but stays mounted, so both libraries keep their element even when a virtualized column scrolls it away; a placeholder of its height opens at the target.
- **The overlay** is the prototype's own, not a library's, so both libraries drive the same swing. Its position is in Motion values, outside React.

## Findings

The design chosen from these findings is recorded in [ADR 0039](../../docs/adr/0039-drag-and-drop-settled-by-the-prototype.md): `@dnd-kit/core`, columns that position their cards absolutely, a threshold of 50 cards, dragging by the whole card and swinging from the grab point. They are the prototype's defaults; the settings above switch back to the alternatives.

Measurements of 2026-11-30 with the designed cards: on the desktop, Chromium 159.0.8154.6 (Playwright's build) with a 4× CPU slowdown, median of three runs; on a phone, a Samsung Galaxy A54 with Chrome (see [Phone](#phone)).

**The design works with both libraries.** Data-driven drop positions, the swing overlay, keyboard moves, auto-scrolling, off-screen moves, touch long press and reduced motion behave the same in plain and virtualized columns.

**Picking a card up costs one long frame in every configuration**, growing with the number of mounted cards:

| Board                                       | core       | react      |
| ------------------------------------------- | ---------- | ---------- |
| 1 × 500 virtualized                         | 67 ms      | 100–117 ms |
| 5 × 100 virtualized                         | 100 ms     | 217–233 ms |
| plain 100 (CSS positions) + virtualized 400 | 183–217 ms | 400 ms     |
| 5 × 100 plain (CSS positions)               | 500–517 ms | 1.3 s      |

- With `@dnd-kit/react`, starting a drag injects a stylesheet (style recalculation of every element, then a full layout) and reads the position of every draggable.
- With `@dnd-kit/core`, the cost isn't in re-rendering the cards: moving its `useDraggable` into a thin wrapper, so that only the wrapper re-renders, made no measurable difference. Where the time goes is still to be found.

**While the card moves**, leaving out the pick-up frame, the longest plain column that held the target (no frame over 50 ms, 95th percentile at frame rate) in all three runs:

| Plain columns make room with          | core                         | react |
| ------------------------------------- | ---------------------------- | ----- |
| CSS positions (`plain=css`)           | 50                           | 25    |
| Motion's layout animations (ADR 0023) | 25 (50 in two runs of three) | 25    |

Each change of target index in a plain column costs work proportional to its length: with Motion, every card in the column is measured; with CSS positions, every card is re-positioned. Fully virtualized boards held the target in every run with core, and missed it by one frame per drag with react on 5 × 100.

**On the phone** (`@dnd-kit/core`, CSS positions, three runs each), every drag kept frame rate while the card moved, up to the longest plain column measured:

| Board                       | First render | 95% of frames within | Longest frame | Frames over 50 ms |
| --------------------------- | ------------ | -------------------- | ------------- | ----------------- |
| 5 × 100 virtualized         | 309 ms       | 16.7 ms              | 25–33 ms      | 0                 |
| plain 25 + virtualized 475  | 306 ms       | 16.7 ms              | 16.8–16.9 ms  | 0–1               |
| plain 50 + virtualized 450  | 524 ms       | 16.7 ms              | 25–42 ms      | 0                 |
| plain 100 + virtualized 400 | 552 ms       | 16.7 ms              | 42–67 ms      | 0–1               |

The one frame over 50 ms with a plain column of 100, in two runs of three, is the pick-up frame, the longest one on the desktop as well. The phone is faster than the desktop with a 4× slowdown, so the desktop measurement is the stricter one: with `@dnd-kit/core` and CSS positions, the shortest plain column that missed the target was 100 cards, which puts the threshold at **50** (half of it, ADR 0023).

**Time to first render** of 500 cards on the desktop: 0.6–0.9 s virtualized; about 2.1 s plain with core; about 2.9 s plain with react.

**`@dnd-kit/react` 0.5 needed workarounds** that core didn't:

- It stops `pointermove` from propagating past the document, so the prototype listens in the capture phase.
- Its pointer sensor binds before React sets a handle ref and doesn't rebind, so the handle is looked up inside the card's element.
- It is still before 1.0.

**Changes found necessary for step 3:**

- Card slots need `memo`, because the React Compiler doesn't memoize elements created in a loop.
- ARIA positions should describe the saved order, so they stay the same during a drag.
- An off-screen target in a virtualized column has to wait for newly mounted cards to be measured before the card glides in.
- Virtualized cards make room with a transition only during a drag; otherwise the correction from estimated to measured heights would animate.
- Card states with a thicker border draw it as an outline, so a state never changes the measured layout.
- The virtualizer has to learn that the dragged card's slot collapsed in the same update that collapses it. Otherwise it lays the column out for a frame with the card's old height: the placeholder shows below the card, then slides up under it.
- The swing takes the pointer's speed from its own events, smoothed over the last few of them. Motion's per-frame velocity drops to zero whenever events arrive less often than every 30 ms, as touch events can on a busy phone, and the card then hardly swings. A finger moves sideways more slowly than a mouse, so touch reaches the full tilt at half the speed.
- The virtualizer shifts the scroll position when an item entirely above the visible area changes size. A dragged first card's collapsed slot (zero high at offset 0) counts as such, so the collapse and restore of the dragged card's slot have to be left out of that, or dropping the first card back in place scrolls the column by a card's height.
- The swing follows the card's movement over the board, not over the screen: auto-scrolling carries the card across the columns while the pointer stands still, and it swings with that too.
- While a card is dragged, nothing on the board may be selectable and no context menu may open. On Chrome for Android, a finger held still on a dragged card is then over the placeholder or another card, and a long press there would start a text selection, which takes the touch over and sends `touchcancel`; that ends the drag. (To be confirmed on the phone: the meter lists the browser events before a cancelled drag.)
- On phones, a column's width comes from the viewport, not from `rem`: Firefox for Android scales `rem` with the system font size, and a `rem`-based width there pushed the next column off the screen.
- Auto-scrolling sideways on a phone is too fast: holding a card at the edge for about a second crosses all five columns.
