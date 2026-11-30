# 0023. Drag and drop, animation and virtualization

- **Status:** Accepted (2026-11-22). The virtualization threshold is **provisional** until the prototype's measurements are recorded in their own ADR (see Threshold below).
- **Date:** 2026-11-20
- **Revised:** 2026-11-30 (the provisional threshold is set at 50 cards, completing this ADR; replaced: Motion layout animations for cards making room, now CSS transitions on positions computed from data in every column; the swing around the card's top centre, now around the point where it was grabbed; and the frame target's scope, now the frames while the card moves, not the one in which it is picked up. The prototype also chose `@dnd-kit/core` over `@dnd-kit/react`. ADR 0039 records these decisions)
- **Related:** requirements §4.5, §8.3, §8.4, §8.5, §8.7, §9.2, §13.5, §13.6, §14.5 · architecture: [Frontend](../architecture.md#23-frontend)

## Context

The board needs:
- a dragged card that swings like a card held by its top edge, settling with a spring (§8.5);
- smooth drops and room-making;
- off-screen targets with a short glide-jump-glide sequence;
- mouse, touch (long press on the handle) and keyboard support, with screen-reader announcements;
- reduced-motion variants;
- the same behaviour in virtualized columns as in short ones: off-screen targets, auto-scrolling, keyboard moves, focus and animations (§14.5).

The threshold for virtualization must come from measurements (§14.5). Libraries built on native HTML5 drag and drop can't animate the drag image, and `react-beautiful-dnd` is deprecated (§4.5).

## Decision

- **dnd-kit** (`@dnd-kit/core`, `@dnd-kit/sortable`) for:
  - sensors: pointer with a distance threshold, touch with a long-press delay on the handle only, and keyboard;
  - auto-scrolling;
  - screen-reader announcements.
- **Custom `DragOverlay` with Motion.** The pointer's horizontal velocity feeds a spring-damped rotation around the card's top centre, capped at about ±10°. It returns upright when the pointer slows or stops.
- **Data-driven drop positions.** The insertion index comes from the pointer position, the task summaries and the virtualizer's measured item offsets, not from DOM rectangles of mounted cards. Virtualized columns therefore resolve off-screen targets exactly like short columns.
- **Virtualization:** TanStack Virtual for columns longer than the threshold. Cards carry `aria-posinset` and `aria-setsize`; keyboard moves scroll the virtualizer to the target index and keep focus on the card.
- **Animations:** Motion layout animations for cards making room, settling on drop and gliding in from live updates. Animations are tied to board content, so scrolling doesn't break them. Off-screen moves use glide-out → jump → glide-in, with focus following the card (§8.5).
- **Reduced motion:** `MotionConfig reducedMotion="always"` and the swing disabled; cards jump and are highlighted.
- **Ordering of requests:** moves on a board share a TanStack Query mutation scope, so the server receives them in the user's order. Optimistic updates roll back with a message on rejection (§8.5).
- **Prototype first (skeleton step):** a throwaway prototype with 500 synthetic tasks checks this design, compares `@dnd-kit/core` with the newer `@dnd-kit/react`, and measures the threshold.
- **Threshold:** provisionally **50 cards**. Measurement protocol:
  - boards of 500 tasks, as 1 × 500 and as 5 × 100;
  - Chrome with 4× CPU slowdown and a mid-range phone;
  - measured: time to first render and frame times while dragging (target: no frame over 50 ms; 95th percentile under 16.7 ms);
  - the threshold is set at about half the smallest column length that misses the target.

  The results and the final value are recorded in a new ADR before the first demo. That ADR completes this one rather than replacing it: this ADR already decides that the measurement sets the threshold.

## Alternatives considered

- **Pragmatic drag and drop and other HTML5-based libraries.** They can't animate the drag image, so no swing (§4.5).
- **react-beautiful-dnd / hello-pangea/dnd.** Deprecated, or limited for custom overlays and virtualization.
- **React Aria drag and drop.** Excellent accessibility, but built on native drag and drop for mouse input.
- **Virtualizing every column.** Simpler code paths, but short columns lose smooth layout animations for no gain.

## Consequences

- The hardest technical risk is confronted before any board code is written.
- Collision and placement logic is pure and unit-tested (sorting, filtered drops, sorted columns), separate from React.
- If measurements disappoint, the fallback is a higher threshold; the data-driven design keeps both paths identical.
