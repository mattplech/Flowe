// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { inBoardOrder, moved } from './api';

const columns = [{ id: 'a' }, { id: 'b' }, { id: 'c' }, { id: 'done' }];

function ids(list: readonly { id: string }[]) {
  return list.map((column) => column.id);
}

describe('placing a moved column the way the server will', () => {
  it('puts it right after the column it follows', () => {
    expect(ids(moved(columns, 'a', 'b', undefined))).toEqual(['b', 'a', 'c', 'done']);
  });

  it('puts it right before a column when no column to follow is given', () => {
    expect(ids(moved(columns, 'c', undefined, 'a'))).toEqual(['c', 'a', 'b', 'done']);
  });

  it('puts it last before the done column when neither neighbour is there any more', () => {
    expect(ids(moved(columns, 'a', 'gone', 'gone too'))).toEqual(['b', 'c', 'a', 'done']);
  });
});

describe('board order', () => {
  it('compares ordering keys code unit by code unit, like the server', () => {
    const sorted = inBoardOrder([{ orderKey: 'a0' }, { orderKey: 'Zz' }, { orderKey: 'a0V' }]);

    expect(sorted.map((column) => column.orderKey)).toEqual(['Zz', 'a0', 'a0V']);
  });
});
