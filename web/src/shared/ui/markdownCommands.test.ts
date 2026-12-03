// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import {
  applyMarkdownCommand,
  commandForKey,
  type MarkdownCommand,
  type TextSelection,
} from './markdownCommands';

/** Applies a command to text whose selection is marked with « and », and marks the new selection. */
function run(marked: string, command: MarkdownCommand): string {
  const start = marked.indexOf('«');
  const end = marked.indexOf('»') - 1;
  const value = marked.replace('«', '').replace('»', '');
  const selection: TextSelection = { value, start, end };
  const edit = applyMarkdownCommand(selection, command);
  const result = value.slice(0, edit.start) + edit.text + value.slice(edit.end);
  return (
    result.slice(0, edit.selectionStart) +
    '«' +
    result.slice(edit.selectionStart, edit.selectionEnd) +
    '»' +
    result.slice(edit.selectionEnd)
  );
}

describe('the Markdown toolbar', () => {
  it('wraps the selection, and unwraps it when applied again', () => {
    expect(run('Make «this» bold', 'bold')).toBe('Make **«this»** bold');
    expect(run('Make **«this»** bold', 'bold')).toBe('Make «this» bold');
    expect(run('Make «this» italic', 'italic')).toBe('Make _«this»_ italic');
  });

  it('puts the caret between the markers when nothing is selected', () => {
    expect(run('Bold: «»', 'bold')).toBe('Bold: **«»**');
  });

  it('wraps a word in code, and several lines in a code block', () => {
    expect(run('Run «npm test» now', 'code')).toBe('Run `«npm test»` now');
    expect(run('«one\ntwo»', 'code')).toBe('```\n«one\ntwo»\n```');
  });

  it('turns the selection into a link and selects the address', () => {
    expect(run('See «the docs»', 'link')).toBe('See [the docs](«url»)');
    expect(run('See «»', 'link')).toBe('See [«link text»](url)');
  });

  it('starts every selected line with a list marker, and removes it when all have one', () => {
    expect(run('«one\ntwo»', 'bulletedList')).toBe('«- one\n- two»');
    expect(run('«- one\n- two»', 'bulletedList')).toBe('«one\ntwo»');
    expect(run('«one\ntwo»', 'numberedList')).toBe('«1. one\n2. two»');
    expect(run('«one»', 'checklist')).toBe('«- [ ] one»');
    expect(run('«- [x] done»', 'checklist')).toBe('«done»');
  });

  it('applies a line command to the whole line the caret is on', () => {
    expect(run('first\nsec«»ond\nthird', 'heading')).toBe('first\n## second«»\nthird');
  });

  it('knows the usual shortcuts, with Ctrl or ⌘', () => {
    const key = (code: string, modifiers: Partial<KeyboardEvent> = {}) =>
      commandForKey({
        key: '',
        code,
        ctrlKey: false,
        metaKey: false,
        shiftKey: false,
        altKey: false,
        ...modifiers,
      });

    expect(key('KeyB', { ctrlKey: true })).toBe('bold');
    expect(key('KeyI', { metaKey: true })).toBe('italic');
    expect(key('KeyK', { ctrlKey: true })).toBe('link');
    expect(key('Digit8', { ctrlKey: true, shiftKey: true })).toBe('bulletedList');
    expect(key('KeyB')).toBeUndefined();
    expect(key('KeyB', { ctrlKey: true, altKey: true })).toBeUndefined();
  });
});
