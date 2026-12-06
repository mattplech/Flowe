// SPDX-License-Identifier: AGPL-3.0-or-later

import { act, renderHook } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { useHiddenWhileScrollingDown } from './useHiddenWhileScrollingDown';

function scrollTo(position: number) {
  act(() => {
    Object.defineProperty(window, 'scrollY', { value: position, configurable: true });
    window.dispatchEvent(new Event('scroll'));
  });
}

describe('the header on phones', () => {
  beforeEach(() => {
    Object.defineProperty(document.documentElement, 'scrollHeight', {
      value: 5000,
      configurable: true,
    });
    Object.defineProperty(window, 'scrollY', { value: 0, configurable: true });
  });

  afterEach(() => {
    Reflect.deleteProperty(document.documentElement, 'scrollHeight');
    Reflect.deleteProperty(window, 'scrollY');
  });

  it('hides while the page scrolls down and comes back when it scrolls up', () => {
    const { result } = renderHook(() => useHiddenWhileScrollingDown(true));
    expect(result.current).toBe(false);

    scrollTo(300);
    expect(result.current).toBe(true);

    scrollTo(250);
    expect(result.current).toBe(false);

    scrollTo(400);
    expect(result.current).toBe(true);
  });

  it('ignores small movements', () => {
    const { result } = renderHook(() => useHiddenWhileScrollingDown(true));
    scrollTo(300);

    scrollTo(296);
    expect(result.current).toBe(true);
  });

  it('is always shown near the top of the page', () => {
    const { result } = renderHook(() => useHiddenWhileScrollingDown(true));
    scrollTo(40);
    expect(result.current).toBe(false);
  });

  it('stays in place where it is not enabled, such as on desktops', () => {
    const { result } = renderHook(() => useHiddenWhileScrollingDown(false));
    scrollTo(300);
    expect(result.current).toBe(false);
  });
});
