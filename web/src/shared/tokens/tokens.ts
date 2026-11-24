// SPDX-License-Identifier: AGPL-3.0-or-later

/**
 * The design tokens, defined once (architecture: Frontend, Design tokens and themes). The build
 * turns them into CSS variables for the light and the dark theme (tokens.gen.css); components use
 * only the variables. The default theme follows the system.
 */

export interface Palette {
  background: string;
  surface: string;
  border: string;
  text: string;
  textMuted: string;
  accent: string;
  accentHover: string;
  onAccent: string;
  link: string;
  danger: string;
  dangerSurface: string;
  focus: string;
}

export const palettes: Record<'light' | 'dark', Palette> = {
  light: {
    background: '#f5f6f8',
    surface: '#ffffff',
    border: '#d5d9e0',
    text: '#1a1e26',
    textMuted: '#555c6b',
    accent: '#3149c4',
    accentHover: '#263aa3',
    onAccent: '#ffffff',
    link: '#2f46bd',
    danger: '#b3261e',
    dangerSurface: '#fdecea',
    focus: '#3149c4',
  },
  dark: {
    background: '#111419',
    surface: '#1a1e26',
    border: '#353c49',
    text: '#e7e9ee',
    textMuted: '#a5acba',
    accent: '#8fa3ff',
    accentHover: '#aab9ff',
    onAccent: '#0c111f',
    link: '#a3b4ff',
    danger: '#ff8f85',
    dangerSurface: '#3b1e1c',
    focus: '#8fa3ff',
  },
};

export const space = {
  1: '0.25rem',
  2: '0.5rem',
  3: '0.75rem',
  4: '1rem',
  5: '1.5rem',
  6: '2rem',
  7: '3rem',
};

export const radius = {
  small: '0.375rem',
  medium: '0.625rem',
  large: '1rem',
  round: '999px',
};

export const font = {
  family: "'Inter Variable', system-ui, sans-serif",
  sizeSmall: '0.875rem',
  sizeBody: '1rem',
  sizeLarge: '1.25rem',
  sizeTitle: '1.75rem',
  weightRegular: '400',
  weightMedium: '550',
  weightBold: '650',
  lineHeight: '1.5',
};

export const motion = {
  durationShort: '120ms',
  durationMedium: '200ms',
  easing: 'cubic-bezier(0.2, 0, 0, 1)',
};

export const shadow = {
  raised: '0 1px 2px rgb(0 0 0 / 0.08), 0 4px 12px rgb(0 0 0 / 0.08)',
};
