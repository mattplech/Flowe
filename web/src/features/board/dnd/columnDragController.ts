// SPDX-License-Identifier: AGPL-3.0-or-later

import { announce } from './dragController';
import { boardModel, overlayX, overlayY, useDragState } from './dragStore';
import { columnIndexAt } from './placement';

// Dragging a column by its header (requirements §8.2). The column stays where it is, dimmed, while
// a copy of its header follows the pointer and a marker shows where it would land; the done column
// neither moves nor has a column after it. The keyboard moves columns with "Move left" and "Move
// right" in the column menu instead (requirements §13.6).

interface ColumnDragSession {
  columnId: string;
  name: string;
  /** The other movable columns, left to right. */
  others: readonly string[];
  originIndex: number;
  /** The others' left edges, middles and right edges in the board's content. */
  edges: readonly { left: number; middle: number; right: number }[];
  /** The space between two columns. */
  gap: number;
  grabOffset: { x: number; y: number };
  pointerX: number;
}

let current: ColumnDragSession | null = null;
let removeListeners: (() => void) | null = null;

function boardScroller(): HTMLElement | null {
  return document.querySelector<HTMLElement>('[data-board-scroller]');
}

function columnElement(columnId: string): HTMLElement | null {
  return document.querySelector<HTMLElement>(`[data-column-id="${columnId}"]`);
}

/** The pointer's x in the board's content, so auto-scrolling moves the target with it. */
function contentX(x: number): number {
  const scroller = boardScroller();
  return scroller ? x - scroller.getBoundingClientRect().left + scroller.scrollLeft : x;
}

function update(): void {
  if (!current) {
    return;
  }
  const index = columnIndexAt(
    current.edges.map((edge) => edge.middle),
    contentX(current.pointerX),
  );
  const state = useDragState.getState().columnDrag;
  if (state && state.index !== index) {
    useDragState.setState({
      columnDrag: { ...state, index, markerLeft: markerLeft(current, index) },
    });
    announce(describe(current, index), 500);
  }
}

/** The middle of the gap the column would land in; none where it is now, which moves nothing. */
function markerLeft(session: ColumnDragSession, index: number): number | null {
  if (index === session.originIndex) {
    return null;
  }
  const next = session.edges[index];
  const previous = session.edges[index - 1];
  return next ? next.left - session.gap / 2 : previous ? previous.right + session.gap / 2 : null;
}

function describe(session: ColumnDragSession, index: number): string {
  return `${session.name}, position ${String(index + 1)} of ${String(session.others.length + 1)}`;
}

/** Picks a column up by its header, with the pointer at `point`. */
export function startColumnDrag(columnId: string, point: { x: number; y: number }): void {
  const model = boardModel();
  const column = model?.columns.get(columnId);
  const element = columnElement(columnId);
  if (!model || !column || column.isDone || !element || current) {
    return;
  }
  const movable = model.columnOrder.filter((id) => model.columns.get(id)?.isDone === false);
  const others = movable.filter((id) => id !== columnId);
  const scroller = boardScroller();
  const origin = scroller ? scroller.getBoundingClientRect().left - scroller.scrollLeft : 0;
  const edges = others.map((id) => {
    const rect = columnElement(id)?.getBoundingClientRect();
    return rect
      ? {
          left: rect.left - origin,
          middle: rect.left + rect.width / 2 - origin,
          right: rect.right - origin,
        }
      : { left: 0, middle: 0, right: 0 };
  });
  const gap = scroller ? Number.parseFloat(getComputedStyle(scroller).columnGap) || 0 : 0;
  const rect = element.getBoundingClientRect();
  current = {
    columnId,
    name: column.name,
    others,
    originIndex: movable.indexOf(columnId),
    edges,
    gap,
    grabOffset: { x: point.x - rect.left, y: point.y - rect.top },
    pointerX: point.x,
  };
  overlayX.set(rect.left);
  overlayY.set(rect.top);
  useDragState.setState({
    columnDrag: { columnId, index: current.originIndex, width: rect.width, markerLeft: null },
  });

  const controller = new AbortController();
  const { signal } = controller;
  const move = (x: number, y: number) => {
    if (!current) {
      return;
    }
    current.pointerX = x;
    overlayX.set(x - current.grabOffset.x);
    overlayY.set(y - current.grabOffset.y);
    update();
  };
  window.addEventListener(
    'pointermove',
    (event) => {
      if (event.pointerType !== 'touch') {
        move(event.clientX, event.clientY);
      }
    },
    { signal, passive: true, capture: true },
  );
  window.addEventListener(
    'touchmove',
    (event) => {
      const touch = event.touches[0];
      if (touch) {
        move(touch.clientX, touch.clientY);
      }
    },
    { signal, passive: true, capture: true },
  );
  window.addEventListener('scroll', update, { signal, passive: true, capture: true });
  for (const type of ['contextmenu', 'selectstart']) {
    window.addEventListener(
      type,
      (event) => {
        event.preventDefault();
      },
      { signal, capture: true },
    );
  }
  removeListeners = () => {
    controller.abort();
  };
  announce(`Picked up ${describe(current, current.originIndex)}.`);
}

function end(commit: boolean): void {
  const session = current;
  const state = useDragState.getState().columnDrag;
  removeListeners?.();
  removeListeners = null;
  current = null;
  useDragState.setState({ columnDrag: null });
  if (!session || !state) {
    return;
  }
  if (commit && state.index !== session.originIndex) {
    boardModel()?.onMoveColumn(session.columnId, state.index);
    announce(`Dropped ${describe(session, state.index)}.`);
  } else {
    announce(`Move cancelled. ${describe(session, session.originIndex)}.`);
  }
}

export function dropColumnDrag(): void {
  end(true);
}

export function cancelColumnDrag(): void {
  end(false);
}
