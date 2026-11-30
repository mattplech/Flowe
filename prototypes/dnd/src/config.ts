// SPDX-License-Identifier: AGPL-3.0-or-later

// The prototype's settings come from the address, so every measured configuration is a link:
//   lib=core|react           which dnd-kit to use: @dnd-kit/core or @dnd-kit/react
//   columns=5x100            five columns of 100 tasks; or a list of lengths, e.g. 100p,400v,
//                            where "p" forces a plain column and "v" a virtualized one
//   virtualize=50            columns with more cards than this are virtualized; "none" turns it off
//   plain=css|motion         how plain (not virtualized) columns make room: absolute positions
//                            with CSS transitions (default), or Motion's layout animations
//   grab=card|handle         a drag starts anywhere on the card (default), or only on its top part
//   anchor=pointer|centre    the dragged card hangs from where it was grabbed (default), or from
//                            the centre of its top edge (its bottom edge when grabbed low)
// The defaults are the design chosen with the prototype (ADR 0039); the others stay for comparison.
//   motion=reduce            reduced motion, whatever the system setting says

export type Library = 'core' | 'react';
export type ColumnMode = 'auto' | 'plain' | 'virtual';

export interface ColumnSpec {
  length: number;
  mode: ColumnMode;
}

export interface Config {
  library: Library;
  columns: ColumnSpec[];
  threshold: number;
  plain: 'motion' | 'css';
  anchor: 'centre' | 'pointer';
  grab: 'handle' | 'card';
  reducedMotion: boolean;
}

export const defaultColumns = '5x100';
export const defaultThreshold = 50;

export function parseColumns(value: string): ColumnSpec[] | undefined {
  const grid = /^(\d+)x(\d+)$/.exec(value);
  if (grid) {
    const count = Number(grid[1]);
    const length = Number(grid[2]);
    return count > 0 && count <= 20
      ? Array.from({ length: count }, () => ({ length, mode: 'auto' }))
      : undefined;
  }
  const specs: ColumnSpec[] = [];
  for (const part of value.split(',')) {
    const match = /^(\d+)([pv]?)$/.exec(part.trim());
    if (!match) return undefined;
    const mode: ColumnMode = match[2] === 'p' ? 'plain' : match[2] === 'v' ? 'virtual' : 'auto';
    specs.push({ length: Number(match[1]), mode });
  }
  return specs.length > 0 && specs.length <= 20 ? specs : undefined;
}

export function readConfig(search: string, systemReducedMotion: boolean): Config {
  const params = new URLSearchParams(search);
  const virtualize = params.get('virtualize');
  const threshold =
    virtualize === 'none'
      ? Number.POSITIVE_INFINITY
      : virtualize !== null && /^\d+$/.test(virtualize)
        ? Number(virtualize)
        : defaultThreshold;
  return {
    library: params.get('lib') === 'react' ? 'react' : 'core',
    columns:
      parseColumns(params.get('columns') ?? defaultColumns) ?? parseColumns(defaultColumns) ?? [],
    threshold,
    plain: params.get('plain') === 'motion' ? 'motion' : 'css',
    anchor: params.get('anchor') === 'centre' ? 'centre' : 'pointer',
    grab: params.get('grab') === 'handle' ? 'handle' : 'card',
    reducedMotion: params.get('motion') === 'reduce' || systemReducedMotion,
  };
}

export function isVirtualized(spec: ColumnSpec, threshold: number): boolean {
  return spec.mode === 'virtual' || (spec.mode === 'auto' && spec.length > threshold);
}
