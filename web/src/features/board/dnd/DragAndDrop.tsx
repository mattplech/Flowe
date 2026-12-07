// SPDX-License-Identifier: AGPL-3.0-or-later

import {
  DndContext,
  KeyboardSensor,
  MouseSensor,
  TouchSensor,
  useDraggable,
  useDroppable,
  useSensor,
  useSensors,
  type CollisionDetection,
  type DragStartEvent,
} from '@dnd-kit/core';
import type { HTMLAttributes, PropsWithChildren } from 'react';
import { cancelColumnDrag, dropColumnDrag, startColumnDrag } from './columnDragController';
import { cancelDrag, dropDrag, startDrag } from './dragController';
import { useDragState } from './dragStore';

// What the board takes from @dnd-kit/core (ADR 0039): the sensors, the start and end of a drag,
// and auto-scrolling. Everything else is the board's own: following the pointer, the target, the
// overlay, the arrow keys and the announcements (dragController.ts).

/** Tells a screen reader how to move a card (requirements §13.6). */
export const dragInstructions =
  'To move this task, press Space, then use the arrow keys. Press Space again to drop it, or Escape to cancel. Press Enter to open it.';

const columnPrefix = 'column:';

/**
 * The "over" column is always the target column of the card being dragged, so dnd-kit's
 * auto-scrolling scrolls that column and the board. A column being dragged is over nothing, so
 * the board, its header's scrolling ancestor, scrolls.
 */
const targetColumn: CollisionDetection = ({ droppableContainers }) => {
  const columnId = useDragState.getState().drag?.target.columnId;
  const container = droppableContainers.find((droppable) => droppable.id === columnId);
  return container ? [{ id: container.id }] : [];
};

function pointOf(event: Event): { x: number; y: number } | null {
  if ('touches' in event) {
    const touch = (event as TouchEvent).touches[0];
    return touch ? { x: touch.clientX, y: touch.clientY } : null;
  }
  if ('clientX' in event) {
    const mouse = event as MouseEvent;
    return { x: mouse.clientX, y: mouse.clientY };
  }
  return null;
}

function onDragStart({ active, activatorEvent }: DragStartEvent): void {
  const id = String(active.id);
  const point = pointOf(activatorEvent);
  if (id.startsWith(columnPrefix)) {
    if (point) {
      startColumnDrag(id.slice(columnPrefix.length), point);
    }
  } else {
    startDrag(id, point);
  }
}

function isColumnDrag(): boolean {
  return useDragState.getState().columnDrag !== null;
}

/** Drag and drop for one board: cards within and between columns, and columns by their header. */
export function DragAndDrop({ children }: PropsWithChildren) {
  const sensors = useSensors(
    // A mouse drag starts after 5 px; a touch drag after a 250 ms long press, so a swipe still
    // scrolls (requirements §8.3, §13.5).
    useSensor(MouseSensor, { activationConstraint: { distance: 5 } }),
    useSensor(TouchSensor, { activationConstraint: { delay: 250, tolerance: 5 } }),
    useSensor(KeyboardSensor, {
      // Enter opens the card; only Space picks it up. Arrow keys never reach this sensor.
      keyboardCodes: { start: ['Space'], cancel: ['Escape'], end: ['Space', 'Enter'] },
      coordinateGetter: (_event, { currentCoordinates }) => currentCoordinates,
    }),
  );
  return (
    <DndContext
      sensors={sensors}
      collisionDetection={targetColumn}
      onDragStart={onDragStart}
      onDragEnd={() => {
        if (isColumnDrag()) {
          dropColumnDrag();
        } else {
          dropDrag();
        }
      }}
      onDragCancel={() => {
        if (isColumnDrag()) {
          cancelColumnDrag();
        } else {
          cancelDrag();
        }
      }}
      accessibility={{
        screenReaderInstructions: { draggable: dragInstructions },
        // The board announces positions from data; dnd-kit only knows the column.
        announcements: {
          onDragStart: () => undefined,
          onDragOver: () => undefined,
          onDragEnd: () => undefined,
          onDragCancel: () => undefined,
        },
      }}
    >
      {children}
    </DndContext>
  );
}

export interface CardDrag {
  /** Registers the element that is dragged. */
  setNode: (element: HTMLElement | null) => void;
  /** The listeners that start a drag with the mouse, touch or the keyboard, anywhere on the card. */
  props: HTMLAttributes<HTMLElement>;
}

/** Makes a card draggable by the whole card (requirements §8.3, ADR 0039), unless `disabled`. */
export function useCardDrag(taskId: string, disabled: boolean): CardDrag {
  const { attributes, listeners, setNodeRef } = useDraggable({ id: taskId, disabled });
  const { onKeyDown, onMouseDown, onTouchStart } = (listeners ?? {}) as Partial<
    Record<string, (event: unknown) => void>
  >;
  // The card has its own role and tab index; dnd-kit adds how to move it. A card that can't be
  // moved is only a button that opens the task, and isn't announced as draggable.
  if (disabled) {
    return { setNode: setNodeRef, props: {} };
  }
  return {
    setNode: setNodeRef,
    props: {
      'aria-describedby': attributes['aria-describedby'],
      'aria-roledescription': attributes['aria-roledescription'],
      onKeyDown,
      onMouseDown,
      onTouchStart,
    },
  };
}

/** Makes a column's header draggable with the mouse and touch (requirements §8.2). */
export function useColumnDrag(columnId: string, disabled: boolean): CardDrag {
  const { listeners, setNodeRef } = useDraggable({ id: columnPrefix + columnId, disabled });
  const { onMouseDown, onTouchStart } = (listeners ?? {}) as Partial<
    Record<string, (event: unknown) => void>
  >;
  // A press on one of the header's controls is for that control, not a drag.
  const fromControl = (event: { target: EventTarget }) =>
    event.target instanceof Element &&
    event.target.closest('button, input, [role="button"]') !== null;
  return {
    setNode: setNodeRef,
    props: {
      onMouseDown: (event) => {
        if (!fromControl(event)) {
          onMouseDown?.(event);
        }
      },
      onTouchStart: (event) => {
        if (!fromControl(event)) {
          onTouchStart?.(event);
        }
      },
    },
  };
}

/** Registers a column's list as a drop area, so auto-scrolling scrolls its column. */
export function useColumnDrop(columnId: string): (element: HTMLElement | null) => void {
  return useDroppable({ id: columnId }).setNodeRef;
}
