// SPDX-License-Identifier: AGPL-3.0-or-later

import { create } from 'zustand';

// An on-screen frame meter, so the phone can be measured without DevTools. While a drag runs, a
// requestAnimationFrame loop records the time between frames; a long task shows as a long gap.
// The targets of ADR 0023: no frame over 50 ms, and the 95th percentile under 16.7 ms.

export interface DragStats {
  label: string;
  frames: number;
  max: number;
  p95: number;
  over50: number;
  durationMs: number;
  /** Each frame over 50 ms, with the drag event that came just before it. */
  long: string[];
}

interface StatsState {
  firstRenderMs: number | null;
  last: DragStats | null;
  history: DragStats[];
}

export const useStats = create<StatsState>(() => ({
  firstRenderMs: null,
  last: null,
  history: [],
}));

declare global {
  interface Window {
    __dnd?: StatsState;
  }
}

function publish(): void {
  window.__dnd = useStats.getState();
}

/** Time from the start of navigation to the first frame painted after the board rendered. */
export function markFirstRender(): void {
  requestAnimationFrame(() => {
    // The message runs after the frame's paint, the closest a page gets to "painted".
    const channel = new MessageChannel();
    channel.port1.onmessage = () => {
      useStats.setState({ firstRenderMs: Math.round(performance.now()) });
      publish();
    };
    channel.port2.postMessage(null);
  });
}

let frameTimes: number[] = [];
let longFrames: string[] = [];
let lastMark = { name: 'start', at: 0 };

/** Names the drag events, so long frames can be traced to what caused them. */
export function mark(name: string): void {
  if (running) lastMark = { name, at: performance.now() };
}
let lastFrame = 0;
let startedAt = 0;
let running = false;
let label = '';
let note = '';

/** Adds a note to the running measurement's label, such as why a drag was cancelled. */
export function noteMeasuring(text: string): void {
  if (running) note = text;
}

function tick(now: number): void {
  if (!running) return;
  if (lastFrame > 0) {
    frameTimes.push(now - lastFrame);
    if (now - lastFrame > 50) {
      longFrames.push(
        `${String(Math.round(now - lastFrame))} ms, ${String(Math.round(lastFrame - lastMark.at))} ms after ${lastMark.name}`,
      );
    }
  }
  lastFrame = now;
  requestAnimationFrame(tick);
}

export function startMeasuring(name: string): void {
  if (running) return;
  running = true;
  label = name;
  note = '';
  frameTimes = [];
  longFrames = [];
  lastFrame = 0;
  lastMark = { name: 'start', at: performance.now() };
  startedAt = performance.now();
  requestAnimationFrame(tick);
}

export function stopMeasuring(): void {
  if (!running) return;
  running = false;
  const sorted = [...frameTimes].sort((a, b) => a - b);
  const p95 = sorted[Math.min(sorted.length - 1, Math.floor(sorted.length * 0.95))] ?? 0;
  const stats: DragStats = {
    label: note ? `${label} (${note})` : label,
    frames: sorted.length,
    max: round(sorted.at(-1) ?? 0),
    p95: round(p95),
    over50: sorted.filter((time) => time > 50).length,
    durationMs: Math.round(performance.now() - startedAt),
    long: longFrames,
  };
  useStats.setState((state) => ({ last: stats, history: [...state.history, stats] }));
  publish();
}

function round(value: number): number {
  return Math.round(value * 10) / 10;
}
