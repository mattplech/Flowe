// SPDX-License-Identifier: AGPL-3.0-or-later

/**
 * What the Markdown toolbar's buttons and shortcuts do to the text (requirements §8.3): each
 * inserts Markdown around the selection or at the start of its lines, and applied again removes it.
 * The field stays a plain text area (ADR 0022).
 */

export type MarkdownCommand =
  'bold' | 'italic' | 'heading' | 'bulletedList' | 'numberedList' | 'checklist' | 'link' | 'code';

export interface TextSelection {
  value: string;
  start: number;
  end: number;
}

/** Replace the text from `start` to `end` with `text`, then select from `selectionStart` to `selectionEnd`. */
export interface TextEdit {
  start: number;
  end: number;
  text: string;
  selectionStart: number;
  selectionEnd: number;
}

export interface MarkdownCommandInfo {
  command: MarkdownCommand;
  label: string;
  /** The key pressed with Ctrl, or ⌘ on Apple devices. */
  key: string;
  shift: boolean;
}

/** The toolbar's buttons in order, with the usual shortcut of each. */
export const markdownCommands: readonly MarkdownCommandInfo[] = [
  { command: 'bold', label: 'Bold', key: 'b', shift: false },
  { command: 'italic', label: 'Italic', key: 'i', shift: false },
  { command: 'heading', label: 'Heading', key: 'h', shift: true },
  { command: 'bulletedList', label: 'Bulleted list', key: '8', shift: true },
  { command: 'numberedList', label: 'Numbered list', key: '7', shift: true },
  { command: 'checklist', label: 'Checklist', key: 'l', shift: true },
  { command: 'link', label: 'Link', key: 'k', shift: false },
  { command: 'code', label: 'Code', key: 'e', shift: false },
];

/** The command a key press asks for, if any. `code` is the physical key, which Shift doesn't change. */
export function commandForKey(event: {
  key: string;
  code: string;
  ctrlKey: boolean;
  metaKey: boolean;
  shiftKey: boolean;
  altKey: boolean;
}): MarkdownCommand | undefined {
  if (!(event.ctrlKey || event.metaKey) || event.altKey) {
    return undefined;
  }
  const pressed =
    /^(Key|Digit)(.)$/.exec(event.code)?.[2]?.toLowerCase() ?? event.key.toLowerCase();
  return markdownCommands.find((info) => info.key === pressed && info.shift === event.shiftKey)
    ?.command;
}

export function applyMarkdownCommand(selection: TextSelection, command: MarkdownCommand): TextEdit {
  switch (command) {
    case 'bold':
      return wrap(selection, '**');
    case 'italic':
      return wrap(selection, '_');
    case 'code':
      return selectedText(selection).includes('\n') ? fence(selection) : wrap(selection, '`');
    case 'link':
      return link(selection);
    case 'heading':
      return prefixLines(selection, () => '## ');
    case 'bulletedList':
      return prefixLines(selection, () => '- ');
    case 'numberedList':
      return prefixLines(selection, (index) => `${String(index + 1)}. `, /^\d+\. /);
    case 'checklist':
      return prefixLines(selection, () => '- [ ] ', /^- \[[ xX]\] /);
  }
}

function selectedText({ value, start, end }: TextSelection): string {
  return value.slice(start, end);
}

/** Around the selection, or the markers with the caret between them; removed when already there. */
function wrap(selection: TextSelection, marker: string): TextEdit {
  const { value, start, end } = selection;
  const text = selectedText(selection);
  const size = marker.length;
  const wrapped =
    value.slice(start - size, start) === marker && value.slice(end, end + size) === marker;
  if (wrapped) {
    return {
      start: start - size,
      end: end + size,
      text,
      selectionStart: start - size,
      selectionEnd: end - size,
    };
  }
  return {
    start,
    end,
    text: `${marker}${text}${marker}`,
    selectionStart: start + size,
    selectionEnd: end + size,
  };
}

function fence(selection: TextSelection): TextEdit {
  const { start, end } = selection;
  const text = selectedText(selection);
  return {
    start,
    end,
    text: `\`\`\`\n${text}\n\`\`\``,
    selectionStart: start + 4,
    selectionEnd: start + 4 + text.length,
  };
}

/** The selected text becomes the link's text, and the address is selected for typing over. */
function link(selection: TextSelection): TextEdit {
  const { start, end } = selection;
  const text = selectedText(selection);
  if (text === '') {
    const placeholder = 'link text';
    return {
      start,
      end,
      text: `[${placeholder}](url)`,
      selectionStart: start + 1,
      selectionEnd: start + 1 + placeholder.length,
    };
  }
  const urlStart = start + text.length + 3;
  return {
    start,
    end,
    text: `[${text}](url)`,
    selectionStart: urlStart,
    selectionEnd: urlStart + 3,
  };
}

/** A prefix on every line the selection touches, or removed from all of them when each has it. */
function prefixLines(
  selection: TextSelection,
  prefixOf: (index: number) => string,
  existing?: RegExp,
): TextEdit {
  const { value, start, end } = selection;
  const lineStart = value.lastIndexOf('\n', start - 1) + 1;
  const nextBreak = value.indexOf('\n', end > start && value[end - 1] === '\n' ? end - 1 : end);
  const lineEnd = nextBreak === -1 ? value.length : nextBreak;
  const lines = value.slice(lineStart, lineEnd).split('\n');
  const pattern = (index: number) => existing ?? new RegExp(`^${escape(prefixOf(index))}`);
  const remove = lines.every((line, index) => pattern(index).test(line));
  const text = lines
    .map((line, index) => (remove ? line.replace(pattern(index), '') : `${prefixOf(index)}${line}`))
    .join('\n');
  const collapsed = start === end;
  const caret = collapsed ? lineStart + text.length : lineStart;
  return {
    start: lineStart,
    end: lineEnd,
    text,
    selectionStart: caret,
    selectionEnd: lineStart + text.length,
  };
}

function escape(text: string): string {
  return text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
}
