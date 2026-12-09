// SPDX-License-Identifier: AGPL-3.0-or-later

import { afterEach, describe, expect, it } from 'vitest';
import {
  applyAppearance,
  defaultAppearance,
  prefersReducedMotion,
  restoreAppearance,
} from './appearance';

const root = document.documentElement;

afterEach(() => {
  applyAppearance(defaultAppearance);
  localStorage.clear();
});

describe('the device’s appearance (requirements §13.3)', () => {
  it('puts the theme, density and motion on the root element, leaving out what follows the system', () => {
    applyAppearance({ theme: 'dark', cardDensity: 'compact', reduceMotion: 'on' });

    expect(root.dataset.theme).toBe('dark');
    expect(root.dataset.density).toBe('compact');
    expect(root.dataset.reduceMotion).toBe('on');

    applyAppearance({ theme: 'system', cardDensity: 'comfortable', reduceMotion: 'system' });

    expect(root.hasAttribute('data-theme')).toBe(false);
    expect(root.hasAttribute('data-density')).toBe(false);
    expect(root.hasAttribute('data-reduce-motion')).toBe(false);
  });

  it('is restored from this browser’s last visit', () => {
    applyAppearance({ theme: 'light', cardDensity: 'compact', reduceMotion: 'off' });
    root.removeAttribute('data-theme');

    restoreAppearance();

    expect(root.dataset.theme).toBe('light');
  });

  it('starts at the defaults without a stored appearance', () => {
    applyAppearance({ theme: 'dark', cardDensity: 'compact', reduceMotion: 'on' });
    localStorage.clear();

    restoreAppearance();

    expect(root.hasAttribute('data-theme')).toBe(false);
    expect(root.hasAttribute('data-density')).toBe(false);
    expect(root.hasAttribute('data-reduce-motion')).toBe(false);
  });

  it('ignores a damaged stored appearance', () => {
    applyAppearance({ theme: 'dark', cardDensity: 'comfortable', reduceMotion: 'system' });
    localStorage.setItem('flowe.appearance', '{"theme":"sepia"');

    restoreAppearance();

    expect(root.hasAttribute('data-theme')).toBe(false);
  });

  it('reduces motion by the user’s setting, whatever the system says', () => {
    applyAppearance({ theme: 'system', cardDensity: 'comfortable', reduceMotion: 'on' });
    expect(prefersReducedMotion()).toBe(true);

    applyAppearance({ theme: 'system', cardDensity: 'comfortable', reduceMotion: 'off' });
    expect(prefersReducedMotion()).toBe(false);
  });
});
