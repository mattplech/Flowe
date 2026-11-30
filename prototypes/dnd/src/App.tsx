// SPDX-License-Identifier: AGPL-3.0-or-later

import { useEffect, useState, type ChangeEvent } from 'react';
import { useBoard } from './boardStore.ts';
import { Column } from './Column.tsx';
import { defaultColumns, defaultThreshold } from './config.ts';
import { sendTo } from './dragController.ts';
import { useUi } from './dragStore.ts';
import { Overlay } from './Overlay.tsx';
import { adapter, config } from './settings.ts';
import { markFirstRender, useStats } from './stats.ts';

const columnChoices = [
  '5x100',
  '1x500',
  '1x100',
  '1x50',
  '25p,475v',
  '50p,450v',
  '100p,400v',
  '200p,300v',
];
const thresholdChoices = ['none', '0', '25', '50', '100', '200'];

function navigate(name: string, value: string | null): void {
  const params = new URLSearchParams(window.location.search);
  if (value === null) params.delete(name);
  else params.set(name, value);
  window.location.search = params.toString();
}

function Settings() {
  const params = new URLSearchParams(window.location.search);
  const onSelect = (name: string) => (event: ChangeEvent<HTMLSelectElement>) => {
    navigate(name, event.target.value);
  };
  return (
    <div className="settings">
      <label>
        Library
        <select value={config.library} onChange={onSelect('lib')}>
          <option value="core">@dnd-kit/core</option>
          <option value="react">@dnd-kit/react</option>
        </select>
      </label>
      <label>
        Columns
        <select value={params.get('columns') ?? defaultColumns} onChange={onSelect('columns')}>
          {columnChoices.map((choice) => (
            <option key={choice}>{choice}</option>
          ))}
        </select>
      </label>
      <label>
        Virtualize above
        <select
          value={params.get('virtualize') ?? String(defaultThreshold)}
          onChange={onSelect('virtualize')}
        >
          {thresholdChoices.map((choice) => (
            <option key={choice}>{choice}</option>
          ))}
        </select>
      </label>
      <label>
        Plain columns
        <select value={config.plain} onChange={onSelect('plain')}>
          <option value="css">CSS positions</option>
          <option value="motion">Motion layout</option>
        </select>
      </label>
      <label>
        <input
          type="checkbox"
          checked={config.anchor === 'pointer'}
          onChange={(event) => {
            navigate('anchor', event.target.checked ? null : 'centre');
          }}
        />
        Swing from the grab point
      </label>
      <label>
        <input
          type="checkbox"
          checked={config.grab === 'card'}
          onChange={(event) => {
            navigate('grab', event.target.checked ? null : 'handle');
          }}
        />
        Drag by the whole card
      </label>
      <label>
        <input
          type="checkbox"
          checked={config.reducedMotion}
          onChange={(event) => {
            navigate('motion', event.target.checked ? 'reduce' : null);
          }}
        />
        Reduced motion
      </label>
    </div>
  );
}

function Meter() {
  const firstRender = useStats((state) => state.firstRenderMs);
  const last = useStats((state) => state.last);
  // Up to 17 ms counts as frame rate: a 60 Hz frame is 16.7 ms, and frame timestamps jitter.
  const passed = last && last.max <= 50 && last.p95 <= 17;
  return (
    <output className="meter" aria-live="off">
      <span>First render {firstRender === null ? '…' : `${String(firstRender)} ms`}</span>
      {last ? (
        <span className={passed ? 'meter-pass' : 'meter-fail'}>
          {last.label}: {last.frames} frames · 95% within {last.p95} ms · longest {last.max} ms ·{' '}
          {last.over50} over 50 ms
        </span>
      ) : (
        <span>Drag a card to measure its frames.</span>
      )}
    </output>
  );
}

/** Off-screen moves (§8.5) on the last focused card, as automatic sorting would make them. */
/** Which card was opened last, by a click, a tap or Enter: kept beside the meter, outside the
 * settings that phones fold away. */
function Opened() {
  const opened = useUi((state) => state.openedTaskKey);
  return opened ? (
    <span className="opened" role="status">
      Opened {opened}
    </span>
  ) : null;
}

function Moves() {
  const [focused, setFocused] = useState<string | null>(null);
  useEffect(() => {
    const onFocus = (event: FocusEvent) => {
      const id = (event.target as HTMLElement).dataset['cardId'];
      if (id) setFocused(id);
    };
    document.addEventListener('focusin', onFocus);
    return () => {
      document.removeEventListener('focusin', onFocus);
    };
  }, []);
  const send = (toNext: boolean) => {
    const { columns, columnOrder } = useBoard.getState();
    if (!focused) return;
    const from = columnOrder.find((id) => columns[id]?.taskIds.includes(focused));
    if (!from) return;
    const to = toNext
      ? (columnOrder[(columnOrder.indexOf(from) + 1) % columnOrder.length] ?? from)
      : from;
    const length = columns[to]?.taskIds.filter((id) => id !== focused).length ?? 0;
    void sendTo(focused, to, length);
  };
  return (
    <div className="moves">
      <button
        type="button"
        disabled={!focused}
        onClick={() => {
          send(false);
        }}
      >
        Focused card to the end of its column
      </button>
      <button
        type="button"
        disabled={!focused}
        onClick={() => {
          send(true);
        }}
      >
        …to the end of the next column
      </button>
    </div>
  );
}

function Announcer() {
  const announcement = useUi((state) => state.announcement);
  return (
    <div className="visually-hidden" aria-live="assertive" aria-atomic>
      {announcement}
    </div>
  );
}

const narrow = window.matchMedia('(width < 40rem)').matches;

export function App() {
  const columnOrder = useBoard((state) => state.columnOrder);
  const dragging = useUi((state) => state.drag !== null);
  useEffect(() => {
    markFirstRender();
  }, []);
  return (
    <div className="app">
      <header className="toolbar">
        <h1>Drag and drop · {adapter.name}</h1>
        <Meter />
        <Opened />
        {/* Folded on phones, where the board needs the height. */}
        <details className="controls" open={!narrow}>
          <summary>Settings and actions</summary>
          <Settings />
          <Moves />
        </details>
      </header>
      <main className="board" data-dragging={dragging || undefined}>
        {columnOrder.map((id) => (
          <Column key={id} columnId={id} />
        ))}
      </main>
      <Overlay />
      <Announcer />
    </div>
  );
}
