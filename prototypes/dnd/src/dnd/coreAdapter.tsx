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
import type { PropsWithChildren } from 'react';
import { cancelDrag, dropDrag, startDrag } from '../dragController.ts';
import { useUi } from '../dragStore.ts';
import { instructions, type CardDrag, type DndAdapter } from './adapter.ts';

// @dnd-kit/core 6. Its collision detection is replaced: the "over" column is always the
// controller's target column, which is what its auto-scroller scrolls.

const targetColumn: CollisionDetection = ({ droppableContainers }) => {
  const columnId = useUi.getState().drag?.target.columnId;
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
  const point = pointOf(activatorEvent);
  startDrag(String(active.id), point ? 'pointer' : 'keyboard', point);
}

function Provider({ children }: PropsWithChildren) {
  const sensors = useSensors(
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
      onDragEnd={dropDrag}
      onDragCancel={cancelDrag}
      accessibility={{
        screenReaderInstructions: { draggable: instructions },
        // The controller announces positions from data; dnd-kit only knows the column.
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

function useCardDrag(taskId: string): CardDrag {
  const { attributes, listeners, setNodeRef } = useDraggable({ id: taskId });
  const { onKeyDown, onMouseDown, onTouchStart } = (listeners ?? {}) as Record<
    string,
    ((event: unknown) => void) | undefined
  >;
  return {
    rootRef: setNodeRef,
    rootProps: { ...attributes, onKeyDown },
    // Not registered as dnd-kit's activator node: its keyboard sensor accepts only keys pressed on
    // that node, and the keyboard belongs to the whole card. Pointer drags still start only from
    // the top part, because only it carries the mouse and touch listeners.
    handleRef: () => undefined,
    handleProps: { onMouseDown, onTouchStart },
  };
}

function useColumnDrop(columnId: string) {
  return useDroppable({ id: columnId }).setNodeRef;
}

export const coreAdapter: DndAdapter = {
  name: '@dnd-kit/core',
  Provider,
  useCardDrag,
  useColumnDrop,
};
