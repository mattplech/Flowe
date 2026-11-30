# 0039. Drag and drop settled by the prototype

- **Status:** Accepted (2026-11-30)
- **Date:** 2026-11-30
- **Related:** requirements §8.3, §8.5, §13.5, §13.6, §14.5 · architecture: [Frontend](../architecture.md#23-frontend), [Libraries](../architecture.md#24-libraries), [Delivery plan](../architecture.md#31-delivery-plan) · ADR 0022, ADR 0023

## Context

ADR 0023 chose dnd-kit, a custom drag overlay animated with Motion, drop positions computed from data, and TanStack Virtual for long columns. It left three things to a prototype built before any board code:

- whether `@dnd-kit/core` or the newer `@dnd-kit/react` serves the design better;
- whether the design holds up in plain and virtualized columns alike;
- the virtualization threshold, provisionally 50 cards, to be set at about half the shortest plain column that misses the frame target. The target: no frame over 50 ms, and the 95th percentile at frame rate while dragging.

The prototype is in `prototypes/dnd/`; its README describes how it works and how it measures. It renders a board of 500 generated tasks with the cards of the Figma design: tags fitted with the web app's `TagList`, avatars, due dates, checklist and attachment counts, and compact cards in the Done column. It implements the whole design for both libraries behind one small interface, so that only the library differs. It was measured in two ways:

- **Desktop:** Chromium 159 (Playwright's build) with a 4× CPU slowdown, scripted drags, median of three runs.
- **Phone:** a Samsung Galaxy A54 with Chrome, three drags by hand per board, read from the prototype's on-screen frame meter.

### Results

**While the card moves**, the longest plain column that held the frame target in every run (the rest of the board's 500 tasks virtualized; desktop):

| Plain columns make room with | `@dnd-kit/core` | `@dnd-kit/react` |
|---|---|---|
| Absolute positions from data, CSS transitions | 50 | 25 |
| Motion's layout animations | 25 (50 in two runs of three) | 25 |

Fully virtualized boards held the target in every run with `@dnd-kit/core`. On the phone, with `@dnd-kit/core` and CSS positions, every drag kept the 95th percentile at frame rate (16.7 ms) up to the longest plain column measured, 100 cards. The phone is faster than the desktop with a 4× slowdown, so the desktop measurement is the stricter one.

**Picking a card up** costs one long frame, before the card moves, and it grows with the number of mounted cards:

| Board | `@dnd-kit/core`, desktop | `@dnd-kit/react`, desktop | `@dnd-kit/core`, phone |
|---|---|---|---|
| 5 × 100, all virtualized | 100 ms | 217–233 ms | 25–33 ms |
| 100 plain + 400 virtualized | 183–217 ms | 400 ms | 42–67 ms |

With `@dnd-kit/react`, starting a drag injects a stylesheet, which makes the browser recalculate the style of every element and lay out the whole page, and then reads the position of every draggable. With `@dnd-kit/core`, the cost isn't in re-rendering the cards: moving `useDraggable` into a thin wrapper, so that only the wrapper re-renders, made no measurable difference. Where it goes isn't known yet.

**First render** of 500 cards on the desktop: 0.6–0.9 s virtualized; about 2.1 s plain with `@dnd-kit/core`, about 2.9 s with `@dnd-kit/react`, which registers each draggable at a cost. On the phone, 0.3–0.55 s.

**`@dnd-kit/react` 0.5 needed two workarounds** that `@dnd-kit/core` didn't. It stops `pointermove` from propagating past the document. Its pointer sensor binds before React sets a ref to the handle and doesn't bind again, so drags failed intermittently until the handle was looked up inside the card's element. It is still before version 1.0.

Trying the prototype on a phone also changed two parts of the interaction. Dragging only by the card's top part was awkward on a phone, even with a taller top part; dragging by the whole card, with the same long press, felt better and still lets a swipe scroll. A card grabbed near its bottom looked wrong swinging around its top edge.

## Decision

1. **`@dnd-kit/core`** (version 6) supplies the sensors, the start and end of a drag, and auto-scrolling; `@dnd-kit/sortable` isn't used.
   - Sensors: mouse after 5 px of movement, touch after a 250 ms long press with 5 px of tolerance, and keyboard: Space picks up and drops, Escape cancels, and Enter opens the card instead of picking it up.
   - Collision detection always reports the drop target's column, so dnd-kit's auto-scrolling scrolls that column and the board.
   - Everything else is the board's own and independent of the library: following the pointer, computing the target from data, the overlay, the arrow keys, and the screen-reader announcements. dnd-kit's announcements are silenced; it only knows the column, not the position.
2. **Every column positions its cards absolutely**, at offsets computed from measured heights, and cards make room with a CSS transition on their offset during a drag. A virtualized column is the same with only the visible cards mounted. This replaces ADR 0023's Motion layout animations for cards making room. Motion still animates the dragged card: the swing, the settling on drop and the glides of off-screen moves.
3. **The virtualization threshold is 50 cards**: columns with more than 50 cards are virtualized. That is half the shortest plain column that missed the target on the desktop, as ADR 0023's protocol prescribes.
4. **The frame target applies while the card moves:** no frame over 50 ms, and the 95th percentile at frame rate. The frame in which a card is picked up is measured and reported, but not held to the 50 ms limit; reducing it is part of building the board.
5. **The whole card starts a drag** (§8.3, §13.5), with the same thresholds: 5 px of mouse movement, or a 250 ms long press. Its top part holds information only.
6. **The card swings from where it was grabbed** (§8.5).
   - The pivot is the grab point. A card held in its bottom half stands above that point, so its top trails and the tilt is reversed. A card picked up with the keyboard swings from the centre of its top edge.
   - The tilt follows the card's horizontal speed over the board, auto-scrolling included, capped at ±10°. The speed is taken from the pointer's own events, smoothed over the last few, because a per-frame velocity drops to zero when events arrive less often than every 30 ms, as touch events can on a busy phone.
   - A finger moves sideways more slowly than a mouse, so touch reaches the full tilt at 600 px/s and a mouse at 1,200 px/s.
7. **What the board must do, found by the prototype:**
   - The dragged card's slot collapses but stays mounted, also when a virtualized column scrolls it out of view, because dnd-kit holds its element.
   - The virtualizer learns that the slot collapsed in the same update that collapses it, and that change doesn't move the column's scroll position. Otherwise the placeholder shows below the card for a frame before sliding up, and dropping a column's first card back in place scrolls the column by a card's height.
   - An off-screen target in a virtualized column waits until newly mounted cards are measured before the card glides in, or it lands where the estimated heights put it.
   - Cards make room with a transition only during a drag. Otherwise the correction from estimated to measured heights, as cards scroll into view, animates too.
   - ARIA positions describe the saved order, so they don't change during a drag, and cards that don't move don't re-render.
   - List items are memoized explicitly, because the React Compiler doesn't memoize elements created in a loop.
   - Card states drawn with a thicker border use an outline, so a state never changes a card's size.
   - While a card is dragged, nothing on the board can be selected and no context menu opens. Otherwise, on Chrome for Android, a finger held still over another card starts a text selection, the browser cancels the touch, and the drag ends.
   - On phones, a column's width comes from the viewport, not from `rem`. Firefox for Android scales `rem` with the system font size, and a `rem`-based width there pushed the next column off the screen.

## Alternatives considered

- **`@dnd-kit/react`.** Its signal-based design re-renders less, but in the measurements it picked a card up 2–4 times more slowly, rendered 500 plain cards about 40% more slowly, held the target only up to 25 plain cards, and needed two workarounds. It can be measured again once it reaches 1.0; the board's library-specific code is small.
- **Motion's layout animations in plain columns** (ADR 0023). With the designed cards, they held the target only up to 25 plain cards, against 50 with CSS positions, because every change of the target index measures every card in the column.
- **Holding the pick-up frame to the 50 ms limit too.** On the desktop with a 4× slowdown, no configuration met it, not even a fully virtualized board, and no threshold would change that. On the phone, a fully virtualized board picked cards up in 25–33 ms.
- **Dragging by the top part only** (§8.3 until now). Precise, but awkward on a phone: the strip is a small target for a long press.
- **Swinging around the top edge always** (ADR 0023). A card held near its bottom then swings away from the finger.

## Consequences

- The threshold is the provisional value. Columns longer than 50 cards are virtualized; shorter ones render every card.
- All columns share one way of laying out and animating cards, so plain and virtualized columns differ only in which cards are mounted.
- Picking a card up stays a known cost: one long frame, mostly 67–100 ms on the desktop with a 4× slowdown, and under 50 ms on the phone when the board is virtualized. The board in step 3 is measured the same way, and the cause is looked for there.
- `@dnd-kit/core` 6 was last released in December 2024. If it stops working with a future React version, `@dnd-kit/react` is the replacement, behind the same small interface as in the prototype.
- The prototype stays in `prototypes/dnd/` as a reference for step 3, which builds the board in `web/src/features/board` with tests rather than copying it.
- ADR 0023 stays Accepted. This ADR completes it with the threshold, and replaces its Motion layout animations for cards making room, the swing around the card's top edge, and the frame target's scope. The prototype's README has the full measurements.
