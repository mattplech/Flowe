// SPDX-License-Identifier: AGPL-3.0-or-later

import { afterEach, describe, expect, it, vi } from 'vitest';
import { copyText } from './copyText';

function field(value: string) {
  const input = document.createElement('input');
  input.readOnly = true;
  input.value = value;
  document.body.append(input);
  return input;
}

describe('copyText', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    document.body.replaceChildren();
  });

  it('uses the Clipboard API in a secure context', async () => {
    const writeText = vi.fn(() => Promise.resolve());
    vi.stubGlobal('isSecureContext', true);
    vi.stubGlobal('navigator', { clipboard: { writeText } });

    expect(await copyText(field('https://flowe.example.com/register#invite=abc'))).toBe(true);
    expect(writeText).toHaveBeenCalledWith('https://flowe.example.com/register#invite=abc');
  });

  it('copies the selected text the older way over plain HTTP, which has no Clipboard API', async () => {
    const execCommand = vi.fn((command: string) => command === 'copy');
    vi.stubGlobal('isSecureContext', false);
    vi.stubGlobal('navigator', {});
    Object.defineProperty(document, 'execCommand', { value: execCommand, configurable: true });
    const input = field('http://10.0.0.6:8480/register#invite=abc');

    expect(await copyText(input)).toBe(true);
    expect(execCommand).toHaveBeenCalledWith('copy');
    expect(document.activeElement).toBe(input);
    expect(input.selectionStart).toBe(0);
    expect(input.selectionEnd).toBe(input.value.length);
  });
});
