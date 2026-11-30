// SPDX-License-Identifier: AGPL-3.0-or-later

import {
  Accessibility,
  Feedback,
  KeyboardSensor,
  PointerActivationConstraints,
  PointerSensor,
} from '@dnd-kit/dom';
import { DragDropProvider, useDraggable, useDroppable } from '@dnd-kit/react';
import type { PropsWithChildren } from 'react';
import { cancelDrag, dropDrag, startDrag } from '../dragController.ts';
import { instructions, type CardDrag, type DndAdapter } from './adapter.ts';

// @dnd-kit/react 0.5 (the rewrite on @dnd-kit/dom). Its own feedback is turned off, so the
// controller's overlay is the only thing that moves, exactly as with @dnd-kit/core.

const keyboard = KeyboardSensor.configure({
  // Enter opens the card; only Space picks it up. The controller handles the arrow keys.
  keyboardCodes: {
    start: ['Space'],
    cancel: ['Escape'],
    end: ['Space', 'Enter'],
    up: [],
    down: [],
    left: [],
    right: [],
  },
});

// Pointer drags start only from the card's top part, or anywhere on the card with grab=card (the
// card says which in data-grab). The sensor binds inside an effect that tracks the draggable's
// element, so the handle is looked up there: a React ref to it wouldn't be tracked, and the sensor
// would bind before the ref is set (no drag at all, intermittently).
const pointer = PointerSensor.configure({
  activatorElements: (source) => {
    const card = source.element;
    if (card instanceof HTMLElement && card.dataset['grab'] === 'card') return [card];
    return [card?.querySelector('.card-handle') ?? undefined];
  },
  activationConstraints: (event) =>
    event.pointerType === 'touch'
      ? [new PointerActivationConstraints.Delay({ value: 250, tolerance: 5 })]
      : [new PointerActivationConstraints.Distance({ value: 5 })],
});
const sensors = [pointer, keyboard];

function Provider({ children }: PropsWithChildren) {
  return (
    <DragDropProvider
      plugins={(defaults) => [
        ...defaults.filter((plugin) => plugin !== Feedback && plugin !== Accessibility),
        Feedback.configure({ feedback: 'none' }),
        Accessibility.configure({
          screenReaderInstructions: { draggable: instructions },
          // The controller announces positions from data.
          announcements: { dragstart: () => undefined, dragend: () => undefined },
        }),
      ]}
      onDragStart={(event) => {
        // The operation keeps the event that started it (pointerdown or keydown) and the
        // pointer's starting position; the event's own nativeEvent is not the activator.
        const { activatorEvent, position, source } = event.operation;
        if (!source) return;
        const keyboard = activatorEvent instanceof KeyboardEvent;
        startDrag(
          String(source.id),
          keyboard ? 'keyboard' : 'pointer',
          keyboard ? null : { ...position.initial },
        );
      }}
      onDragEnd={(event) => {
        if (event.canceled) cancelDrag();
        else dropDrag();
      }}
    >
      {children}
    </DragDropProvider>
  );
}

function useCardDrag(taskId: string): CardDrag {
  const { ref } = useDraggable({ id: taskId, sensors });
  return {
    rootRef: ref,
    rootProps: { tabIndex: 0, role: 'button', 'aria-roledescription': 'draggable' },
    handleRef: () => undefined,
    handleProps: {},
  };
}

function useColumnDrop(columnId: string) {
  return useDroppable({ id: columnId }).ref;
}

export const reactAdapter: DndAdapter = {
  name: '@dnd-kit/react',
  Provider,
  useCardDrag,
  useColumnDrop,
};
