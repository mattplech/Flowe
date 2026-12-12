// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { validateBoardSearch } from './search';

describe('the board’s address', () => {
  it('keeps the task and the dialogs it knows, and drops the rest', () => {
    expect(validateBoardSearch({ task: 'WEB-42', details: '', other: 'x' })).toEqual({
      task: 'WEB-42',
      details: '',
    });
    expect(validateBoardSearch({ settings: true })).toEqual({ settings: '' });
    expect(validateBoardSearch({ activity: '' })).toEqual({ activity: '' });
    expect(validateBoardSearch({ task: '' })).toEqual({});
  });
});
