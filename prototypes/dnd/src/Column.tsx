// SPDX-License-Identifier: AGPL-3.0-or-later

import { defaultRangeExtractor, useVirtualizer, type Range } from '@tanstack/react-virtual';
import clsx from 'clsx';
import { ArrowUpDown, Ellipsis, Layers, ListFilter, Plus } from 'lucide-react';
import { accentClass } from '../../../web/src/shared/ui/accent.ts';
import { motion } from 'motion/react';
import {
  memo,
  useEffect,
  useRef,
  useState,
  type CSSProperties,
  type Key,
  type ReactNode,
} from 'react';
import { useBoard } from './boardStore.ts';
import { Card } from './Card.tsx';
import { columnElements, observeSlot, slotResizers, slotSize, useUi } from './dragStore.ts';
import { adapter, config } from './settings.ts';

// A column renders its cards in one of three ways:
//  - plain, Motion (the design of ADR 0023): every card in normal flow; Motion's layout animations
//    make room, which measures every card in the column whenever the target index changes;
//  - plain, CSS (?plain=css): every card, positioned absolutely at offsets computed from data; a CSS
//    transition on the offset makes room, with no measuring;
//  - virtualized: like plain CSS, but TanStack Virtual mounts only the visible cards.
// All read the same display list: the dragged card's slot collapsed (it stays mounted, so the
// library keeps its element) and a placeholder at the target index.

const noTasks: readonly string[] = [];

type DisplayItem =
  | { kind: 'card'; key: string; taskId: string; collapsed: boolean; position: number }
  | { kind: 'placeholder'; key: string };

/** ARIA positions describe the saved order, so they don't change while a card is dragged (the
 * announcements describe the move in progress), and cards that don't move don't re-render. */
function displayItems(
  taskIds: readonly string[],
  sourceId: string | null,
  placeholderIndex: number,
): DisplayItem[] {
  const items: DisplayItem[] = [];
  let rest = 0;
  taskIds.forEach((taskId, index) => {
    const collapsed = taskId === sourceId;
    if (!collapsed && rest === placeholderIndex)
      items.push({ kind: 'placeholder', key: 'placeholder' });
    items.push({ kind: 'card', key: taskId, taskId, collapsed, position: index + 1 });
    if (!collapsed) rest++;
  });
  if (placeholderIndex >= rest && placeholderIndex >= 0)
    items.push({ kind: 'placeholder', key: 'placeholder' });
  return items;
}

function useColumnDrag(columnId: string) {
  const sourceId = useUi((state) =>
    state.drag?.sourceColumnId === columnId ? state.drag.taskId : null,
  );
  const placeholderIndex = useUi((state) =>
    state.drag?.target.columnId === columnId ? state.drag.target.index : -1,
  );
  const placeholderSize = useUi((state) =>
    state.drag?.target.columnId === columnId ? state.drag.slotSize : 0,
  );
  return { sourceId, placeholderIndex, placeholderSize };
}

// memo: the React Compiler doesn't memoize elements created in a loop, so without it every card in
// a column would re-render whenever the column does (each time the target index changes).
const CardSlot = memo(function CardSlot({
  taskId,
  position,
  setSize,
  collapsed,
  done,
}: {
  taskId: string;
  position: number;
  setSize: number;
  collapsed: boolean;
  done: boolean;
}) {
  return (
    <div
      role="listitem"
      aria-posinset={position}
      aria-setsize={setSize}
      aria-hidden={collapsed || undefined}
    >
      <Card taskId={taskId} done={done} />
    </div>
  );
});

function SlotContent({
  item,
  setSize,
  done,
}: {
  item: DisplayItem;
  setSize: number;
  done: boolean;
}): ReactNode {
  if (item.kind === 'placeholder') return <div className="placeholder">Drop here</div>;
  return (
    <CardSlot
      taskId={item.taskId}
      position={item.position}
      setSize={setSize}
      collapsed={item.collapsed}
      done={done}
    />
  );
}

function MotionList({
  columnId,
  listRef,
}: {
  columnId: string;
  listRef: (element: HTMLElement | null) => void;
}) {
  const taskIds = useBoard((state) => state.columns[columnId]?.taskIds ?? noTasks);
  const done = useBoard((state) => state.columns[columnId]?.done ?? false);
  const { sourceId, placeholderIndex, placeholderSize } = useColumnDrag(columnId);
  const items = displayItems(taskIds, sourceId, placeholderIndex);
  return (
    <div ref={listRef} className="list" role="list">
      {items.map((item) => (
        <motion.div
          key={item.key}
          layout="position"
          transition={{ duration: 0.2, ease: [0.2, 0, 0, 1] }}
          ref={observeSlot}
          className={clsx('slot', item.kind === 'card' && item.collapsed && 'slot-collapsed')}
          data-slot-id={item.kind === 'card' ? item.taskId : undefined}
          data-collapsed={(item.kind === 'card' && item.collapsed) || undefined}
          style={item.kind === 'placeholder' ? { height: placeholderSize } : {}}
        >
          <SlotContent item={item} setSize={taskIds.length} done={done} />
        </motion.div>
      ))}
    </div>
  );
}

function PositionedList({
  columnId,
  listRef,
  scroller,
  windowed,
}: {
  columnId: string;
  listRef: (element: HTMLElement | null) => void;
  scroller: HTMLDivElement | null;
  windowed: boolean;
}) {
  const taskIds = useBoard((state) => state.columns[columnId]?.taskIds ?? noTasks);
  const done = useBoard((state) => state.columns[columnId]?.done ?? false);
  const { sourceId, placeholderIndex, placeholderSize } = useColumnDrag(columnId);
  const items = displayItems(taskIds, sourceId, placeholderIndex);
  const sourceIndex = items.findIndex((item) => item.kind === 'card' && item.collapsed);

  const virtualizer = useVirtualizer({
    count: items.length,
    getScrollElement: () => scroller,
    estimateSize: (index) => {
      const item = items[index];
      if (!item) return 0;
      if (item.kind === 'placeholder') return placeholderSize;
      return item.collapsed ? 0 : slotSize(item.taskId);
    },
    getItemKey: (index) => items[index]?.key ?? index,
    overscan: 6,
    rangeExtractor: (range: Range) => {
      // Not windowed: every card, positioned like a virtualized column's.
      if (!windowed) return Array.from({ length: range.count }, (_, index) => index);
      // The dragged card stays mounted wherever the column scrolls: the library holds its element.
      const indexes = defaultRangeExtractor(range);
      if (sourceIndex >= 0 && !indexes.includes(sourceIndex)) indexes.push(sourceIndex);
      return indexes.sort((a, b) => a - b);
    },
  });

  useEffect(() => {
    // When an item changes size, the virtualizer shifts the scroll position by the difference if
    // the item lies entirely above the visible area, so that the content in view stays put. The
    // dragged card's collapsed slot counts as such when it is the column's first (zero high at
    // offset 0), and restoring it would scroll the column by a card's height. Collapsing and
    // restoring that slot never moves the content in view, so they are left out.
    let ownResize = false;
    virtualizer.shouldAdjustScrollPositionOnItemSizeChange = (item, _delta, instance) =>
      !ownResize &&
      item.end <= (instance.scrollOffset ?? 0) &&
      instance.scrollDirection !== 'backward';
    slotResizers.set(columnId, (taskId, size) => {
      const index = virtualizer.measurementsCache.findIndex((item) => item.key === taskId);
      if (index < 0) return;
      ownResize = true;
      virtualizer.resizeItem(index, size);
      ownResize = false;
    });
    return () => {
      slotResizers.delete(columnId);
    };
  }, [columnId, virtualizer]);

  // One ref callback per card for the column's lifetime. A new callback on every render would make
  // React detach and re-attach every slot, and the virtualizer would measure them all again, forcing
  // a layout each time the target index changes.
  const [slotRefs] = useState(() => new Map<Key, (element: HTMLElement | null) => () => void>());
  const slotRef = (key: Key) => {
    let ref = slotRefs.get(key);
    if (!ref) {
      ref = (element) => {
        virtualizer.measureElement(element);
        const stop = observeSlot(element);
        return () => {
          stop?.();
        };
      };
      slotRefs.set(key, ref);
    }
    return ref;
  };

  return (
    <div
      ref={listRef}
      className="list list-virtual"
      role="list"
      style={{ height: virtualizer.getTotalSize() }}
    >
      {virtualizer.getVirtualItems().map((row) => {
        const item = items[row.index];
        if (!item) return null;
        const style: CSSProperties = { transform: `translateY(${String(row.start)}px)` };
        if (item.kind === 'placeholder') style.height = placeholderSize;
        return (
          <div
            key={row.key}
            data-index={row.index}
            ref={slotRef(row.key)}
            className={clsx(
              'slot',
              'slot-virtual',
              item.kind === 'card' && item.collapsed && 'slot-collapsed',
            )}
            data-slot-id={item.kind === 'card' ? item.taskId : undefined}
            data-collapsed={(item.kind === 'card' && item.collapsed) || undefined}
            style={style}
          >
            <SlotContent item={item} setSize={taskIds.length} done={done} />
          </div>
        );
      })}
    </div>
  );
}

export function Column({ columnId }: { columnId: string }) {
  const name = useBoard((state) => state.columns[columnId]?.name ?? '');
  const count = useBoard((state) => state.columns[columnId]?.taskIds.length ?? 0);
  const virtualized = useBoard((state) => state.columns[columnId]?.virtualized ?? false);
  const color = useBoard((state) => state.columns[columnId]?.color ?? 'slate');
  const done = useBoard((state) => state.columns[columnId]?.done ?? false);
  const dropRef = adapter.useColumnDrop(columnId);
  const column = useRef<HTMLElement | null>(null);
  // State, not a ref: the virtualizer needs the scroll container on a render after it mounts.
  const [scroller, setScroller] = useState<HTMLDivElement | null>(null);
  const list = useRef<HTMLElement | null>(null);

  useEffect(() => {
    if (column.current && scroller && list.current) {
      columnElements.set(columnId, { column: column.current, scroller, list: list.current });
    }
    return () => {
      columnElements.delete(columnId);
    };
  }, [columnId, scroller]);

  const listRef = (element: HTMLElement | null) => {
    list.current = element;
    dropRef(element);
  };

  return (
    <section ref={column} className="column" aria-labelledby={`${columnId}-name`}>
      {/* The design's column header and "New task" button. Sorting, filtering, the column's
          options and creating tasks aren't part of the prototype, so their controls are disabled. */}
      <header className="column-header">
        <span className={clsx('column-color', accentClass(color))} aria-hidden />
        <h2 id={`${columnId}-name`}>{name}</h2>
        <span className="column-count">{count}</span>
        {virtualized && (
          <span className="column-badge" role="img" aria-label="Virtualized" title="Virtualized">
            <Layers size={14} aria-hidden />
          </span>
        )}
        <span className="column-actions">
          <button type="button" className="column-action" aria-label="Sort" disabled>
            <ArrowUpDown size={16} aria-hidden />
          </button>
          <button type="button" className="column-action" aria-label="Filter" disabled>
            <ListFilter size={16} aria-hidden />
          </button>
          <button type="button" className="column-action" aria-label="Column options" disabled>
            <Ellipsis size={16} aria-hidden />
          </button>
        </span>
      </header>
      {/* Done columns have no "New task" button (the design's New task button). */}
      {!done && (
        <button type="button" className="new-task" disabled>
          <Plus size={16} aria-hidden />
          New task
        </button>
      )}
      {virtualized || config.plain === 'css' ? (
        <div ref={setScroller} className="column-scroller">
          <PositionedList
            columnId={columnId}
            listRef={listRef}
            scroller={scroller}
            windowed={virtualized}
          />
        </div>
      ) : (
        <motion.div ref={setScroller} className="column-scroller" layoutScroll>
          <MotionList columnId={columnId} listRef={listRef} />
        </motion.div>
      )}
    </section>
  );
}
