// SPDX-License-Identifier: AGPL-3.0-or-later

import { create } from 'zustand';

/** How long the "Undo" popup of a removal stays before the removal is sent (requirements §8.3). */
export const undoDelayMs = 5000;

/** At most this many popups show; one more sends the oldest removal at once (ADR 0041). */
export const maxPendingRemovals = 3;

/**
 * A removal the user can still undo, such as unassigning someone from a task (ADR 0041). The item
 * is hidden at once; the request is sent only when the popup runs out.
 */
export interface Removal {
  /** What the popup says, such as "John Smith unassigned from WEB-42". */
  message: string;
  /** What the item belongs to, such as a task's ID: lists filter their pending removals by it. */
  scope: string;
  /** The item within its scope, such as the unassigned member's ID. */
  item: string;
  /**
   * Sends the removal. While the page unloads, `keepalive` asks the browser to finish the request
   * after the page is gone.
   */
  send: (options: { keepalive: boolean }) => Promise<unknown>;
  /**
   * What "Undo" does besides not sending, for a change that was made at once, such as a deletion
   * that moved something to the trash (requirements §8.8): restoring it.
   */
  undo?: (() => void) | undefined;
}

export interface PendingRemoval extends Removal {
  id: string;
  /** While hovered or focused, the countdown waits (ADR 0041). */
  isPaused: boolean;
  /**
   * Sent and waiting for the answer: its popup is gone, but the item stays hidden until the
   * answer updates the lists, so it doesn't flash back meanwhile.
   */
  isSending: boolean;
}

interface Countdown {
  timer: ReturnType<typeof setTimeout> | undefined;
  remaining: number;
  startedAt: number;
}

interface PendingRemovalsState {
  removals: readonly PendingRemoval[];
}

export const usePendingRemovalsStore = create<PendingRemovalsState>(() => ({ removals: [] }));

const countdowns = new Map<string, Countdown>();
const inFlight = new Map<string, Promise<void>>();
let sequence = 0;

/** Hides an item for 5 seconds with an "Undo" popup, then sends its removal. Returns the removal's ID. */
export function scheduleRemoval(removal: Removal): string {
  const { removals } = usePendingRemovalsStore.getState();
  const duplicate = removals.find(
    (pending) => pending.scope === removal.scope && pending.item === removal.item,
  );
  if (duplicate !== undefined) {
    return duplicate.id;
  }
  const waiting = removals.filter((pending) => !pending.isSending);
  if (waiting.length >= maxPendingRemovals && waiting[0] !== undefined) {
    void send(waiting[0].id, false);
  }
  sequence += 1;
  const id = `removal-${String(sequence)}`;
  usePendingRemovalsStore.setState((state) => ({
    removals: [...state.removals, { ...removal, id, isPaused: false, isSending: false }],
  }));
  countdowns.set(id, { timer: undefined, remaining: undoDelayMs, startedAt: Date.now() });
  start(id);
  return id;
}

/**
 * The "Undo" popup of a change that was made at once, such as deleting a task, which went to the
 * trash (requirements §8.8). "Undo" calls `undo`; when the popup runs out, nothing more happens.
 * Returns the popup's ID.
 */
export function offerUndo({ message, undo }: { message: string; undo: () => void }): string {
  return scheduleRemoval({
    message,
    scope: 'undo',
    item: `undo-${String(sequence + 1)}`,
    send: () => Promise.resolve(),
    undo,
  });
}

/** "Undo": the removal is never sent, and the item shows again; a change already made is taken back. */
export function undoRemoval(id: string) {
  const removal = usePendingRemovalsStore.getState().removals.find((pending) => pending.id === id);
  stop(id);
  forget(id);
  removal?.undo?.();
}

/**
 * Takes back the removal of an item, as choosing it again in a list does (ADR 0041). A removal
 * still waiting for its popup to run out is undone, and the item was never removed: the answer is
 * `true`. A removal already on its way can't be stopped, so this waits until it is answered and
 * says `false`: the caller then adds the item again. Without a pending removal it says `false` too.
 */
export async function takeBackRemoval(scope: string, item: string): Promise<boolean> {
  const removal = usePendingRemovalsStore
    .getState()
    .removals.find((pending) => pending.scope === scope && pending.item === item);
  if (removal === undefined) {
    return false;
  }
  if (!removal.isSending) {
    undoRemoval(removal.id);
    return true;
  }
  await inFlight.get(removal.id);
  return false;
}

/** Stops the countdown while the popup is hovered or has focus. */
export function pauseRemoval(id: string) {
  const countdown = countdowns.get(id);
  if (countdown?.timer === undefined) {
    return;
  }
  clearTimeout(countdown.timer);
  countdown.timer = undefined;
  countdown.remaining = Math.max(0, countdown.remaining - (Date.now() - countdown.startedAt));
  setPaused(id, true);
}

export function resumeRemoval(id: string) {
  const countdown = countdowns.get(id);
  if (countdown === undefined || countdown.timer !== undefined) {
    return;
  }
  setPaused(id, false);
  start(id);
}

/**
 * Sends every pending removal at once, as leaving the page or signing out does (ADR 0041). While
 * the page unloads, `keepalive` lets the requests finish after it.
 */
export function flushPendingRemovals({
  keepalive = false,
}: { keepalive?: boolean } = {}): Promise<unknown> {
  return Promise.allSettled(
    usePendingRemovalsStore
      .getState()
      .removals.filter((removal) => !removal.isSending)
      .map((removal) => send(removal.id, keepalive)),
  );
}

/** The items of a scope whose removal is pending, which lists leave out meanwhile. */
export function usePendingItems(scope: string): ReadonlySet<string> {
  const removals = usePendingRemovalsStore((state) => state.removals);
  const items = new Set<string>();
  for (const removal of removals) {
    if (removal.scope === scope) {
      items.add(removal.item);
    }
  }
  return items;
}

function start(id: string) {
  const countdown = countdowns.get(id);
  if (countdown === undefined) {
    return;
  }
  countdown.startedAt = Date.now();
  countdown.timer = setTimeout(() => {
    void send(id, false);
  }, countdown.remaining);
}

function send(id: string, keepalive: boolean): Promise<void> {
  const sending = sendNow(id, keepalive);
  inFlight.set(id, sending);
  return sending.finally(() => {
    inFlight.delete(id);
  });
}

async function sendNow(id: string, keepalive: boolean): Promise<void> {
  const removal = usePendingRemovalsStore
    .getState()
    .removals.find((pending) => pending.id === id && !pending.isSending);
  stop(id);
  if (removal === undefined) {
    return;
  }
  usePendingRemovalsStore.setState((state) => ({
    removals: state.removals.map((pending) =>
      pending.id === id ? { ...pending, isSending: true } : pending,
    ),
  }));
  try {
    await removal.send({ keepalive });
  } catch {
    // A failed removal leaves the item in place, so it shows again: the safe direction to fail in.
  } finally {
    forget(id);
  }
}

function stop(id: string) {
  const countdown = countdowns.get(id);
  if (countdown?.timer !== undefined) {
    clearTimeout(countdown.timer);
  }
  countdowns.delete(id);
}

function forget(id: string) {
  usePendingRemovalsStore.setState((state) => ({
    removals: state.removals.filter((removal) => removal.id !== id),
  }));
}

function setPaused(id: string, isPaused: boolean) {
  usePendingRemovalsStore.setState((state) => ({
    removals: state.removals.map((removal) =>
      removal.id === id ? { ...removal, isPaused } : removal,
    ),
  }));
}
