// SPDX-License-Identifier: AGPL-3.0-or-later

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  flushPendingRemovals,
  offerUndo,
  pauseRemoval,
  resumeRemoval,
  scheduleRemoval,
  takeBackRemoval,
  undoDelayMs,
  undoRemoval,
  usePendingRemovalsStore,
} from './pendingRemovals';

function removal(item: string, send = vi.fn(() => Promise.resolve())) {
  return { message: `${item} removed`, scope: 'task-1', item, send };
}

const pendingItems = () =>
  usePendingRemovalsStore.getState().removals.map((pending) => pending.item);

describe('removals waiting for their Undo popup (ADR 0041)', () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(async () => {
    await flushPendingRemovals();
    vi.useRealTimers();
  });

  it('are sent when the time runs out, and forgotten once answered', async () => {
    const pending = removal('tom');
    scheduleRemoval(pending);

    await vi.advanceTimersByTimeAsync(undoDelayMs - 1);
    expect(pending.send).not.toHaveBeenCalled();
    expect(pendingItems()).toEqual(['tom']);

    await vi.advanceTimersByTimeAsync(1);
    expect(pending.send).toHaveBeenCalledWith({ keepalive: false });
    expect(pendingItems()).toEqual([]);
  });

  it('are never sent once undone', async () => {
    const pending = removal('tom');
    const id = scheduleRemoval(pending);

    undoRemoval(id);
    await vi.advanceTimersByTimeAsync(undoDelayMs * 2);

    expect(pending.send).not.toHaveBeenCalled();
    expect(pendingItems()).toEqual([]);
  });

  it('wait while paused, and count on from where they stopped', async () => {
    const pending = removal('tom');
    const id = scheduleRemoval(pending);
    await vi.advanceTimersByTimeAsync(3000);

    pauseRemoval(id);
    await vi.advanceTimersByTimeAsync(60_000);
    expect(pending.send).not.toHaveBeenCalled();

    resumeRemoval(id);
    await vi.advanceTimersByTimeAsync(1999);
    expect(pending.send).not.toHaveBeenCalled();
    await vi.advanceTimersByTimeAsync(1);
    expect(pending.send).toHaveBeenCalled();
  });

  it('send the oldest at once when a fourth one comes', () => {
    const first = removal('a');
    scheduleRemoval(first);
    scheduleRemoval(removal('b'));
    scheduleRemoval(removal('c'));

    scheduleRemoval(removal('d'));

    expect(first.send).toHaveBeenCalled();
    const waiting = usePendingRemovalsStore
      .getState()
      .removals.filter((pending) => !pending.isSending);
    expect(waiting.map((pending) => pending.item)).toEqual(['b', 'c', 'd']);
  });

  it('keep an item hidden while its removal is on its way', async () => {
    let answer: () => void = () => undefined;
    const pending = removal(
      'tom',
      vi.fn(() => new Promise<void>((resolve) => (answer = resolve))),
    );
    scheduleRemoval(pending);

    await vi.advanceTimersByTimeAsync(undoDelayMs);
    expect(pendingItems()).toEqual(['tom']);

    answer();
    await vi.advanceTimersByTimeAsync(0);
    expect(pendingItems()).toEqual([]);
  });

  it('are all sent at once when the page is left, with keepalive while it unloads', async () => {
    const first = removal('a');
    const second = removal('b');
    scheduleRemoval(first);
    scheduleRemoval(second);

    await flushPendingRemovals({ keepalive: true });

    expect(first.send).toHaveBeenCalledWith({ keepalive: true });
    expect(second.send).toHaveBeenCalledWith({ keepalive: true });
    expect(pendingItems()).toEqual([]);
  });

  it('are undone when the item is chosen again while its popup shows', async () => {
    const pending = removal('tom');
    scheduleRemoval(pending);

    expect(await takeBackRemoval('task-1', 'tom')).toBe(true);
    await vi.advanceTimersByTimeAsync(undoDelayMs * 2);

    expect(pending.send).not.toHaveBeenCalled();
    expect(pendingItems()).toEqual([]);
    expect(await takeBackRemoval('task-1', 'tom')).toBe(false);
  });

  it('are answered first when the item is chosen again while they are on their way', async () => {
    let answer: () => void = () => undefined;
    scheduleRemoval(
      removal(
        'tom',
        vi.fn(() => new Promise<void>((resolve) => (answer = resolve))),
      ),
    );
    await vi.advanceTimersByTimeAsync(undoDelayMs);

    let takenBack: boolean | undefined;
    void takeBackRemoval('task-1', 'tom').then((result) => (takenBack = result));
    await vi.advanceTimersByTimeAsync(0);
    expect(takenBack).toBeUndefined();

    answer();
    await vi.advanceTimersByTimeAsync(0);
    expect(takenBack).toBe(false);
  });

  it('offer to undo a change already made: Undo takes it back, and running out does nothing', async () => {
    const restoreTask = vi.fn();
    const restoreColumn = vi.fn();
    offerUndo({ message: 'WEB-42 moved to the trash', undo: restoreTask });
    offerUndo({ message: '“Review” moved to the trash', undo: restoreColumn });
    const [first] = usePendingRemovalsStore.getState().removals;

    undoRemoval(first?.id ?? '');
    expect(restoreTask).toHaveBeenCalledOnce();
    await vi.advanceTimersByTimeAsync(undoDelayMs);

    expect(restoreColumn).not.toHaveBeenCalled();
    expect(usePendingRemovalsStore.getState().removals).toEqual([]);
  });
});
