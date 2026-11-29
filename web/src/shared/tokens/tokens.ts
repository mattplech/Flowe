// SPDX-License-Identifier: AGPL-3.0-or-later

/**
 * The design tokens, defined once (architecture: Frontend, Design tokens and themes). The build
 * turns them into CSS variables for the light and the dark theme (tokens.gen.css); components use
 * only the variables, never a color of their own, so a theme is nothing but a set of values. The
 * default theme follows the system.
 *
 * The names follow the variables of the Figma design (Text/Ink → `text`, Surface/Surface Raised →
 * `surfaceRaised`, Accent/Blue/Soft → `accent-blue-soft`). The light values are the design's. The
 * dark values exist only here, with the same contrast relationships: the design has the light theme alone.
 */

export interface Palette {
  /** The page behind the cards. */
  background: string;
  /** Cards, the header, fields and menus. */
  surface: string;
  /** Quiet fills on a surface: counts, keyboard hints, hovered rows. */
  surfaceRaised: string;
  /** Dividers and the borders of cards. */
  line: string;
  /** Borders of controls, which need 3:1 against their surroundings. */
  border: string;
  text: string;
  textMuted: string;
  primary: string;
  primaryHover: string;
  primaryPressed: string;
  /** The fill of selected items, such as the active filter tab. */
  primarySoft: string;
  /** Text and icons on primary. */
  onPrimary: string;
  link: string;
  focus: string;
  success: string;
  warning: string;
  danger: string;
  dangerSurface: string;
  /** The star of a favorite project. */
  favorite: string;
  shadow: string;
  shadowStrong: string;
}

/**
 * The accent palette: a soft fill and a strong text color in the same hue, solid colors defined
 * per theme rather than transparency, so the contrast never depends on what is behind them
 * (requirements §8.6). Project tags, project icons and avatars use it.
 */
export const accentNames = ['blue', 'violet', 'teal', 'green', 'amber', 'rose', 'slate'] as const;
export type AccentName = (typeof accentNames)[number];

export interface Accent {
  soft: string;
  strong: string;
}

export type Theme = 'light' | 'dark';

export const palettes: Record<Theme, Palette> = {
  light: {
    background: '#f6f7fd',
    surface: '#ffffff',
    surfaceRaised: '#eef1fb',
    line: '#d8def0',
    border: '#7d86ab',
    text: '#121735',
    textMuted: '#545d80',
    primary: '#2f55e4',
    primaryHover: '#2443c2',
    primaryPressed: '#1f369e',
    primarySoft: '#e3eaff',
    onPrimary: '#ffffff',
    link: '#2443c2',
    focus: '#2f55e4',
    success: '#137a55',
    warning: '#9a5b00',
    danger: '#c81e48',
    dangerSurface: '#fde6ec',
    favorite: '#b26b00',
    shadow: '#12173514',
    shadowStrong: '#12173524',
  },
  dark: {
    background: '#0e1120',
    surface: '#161a2c',
    surfaceRaised: '#1f2439',
    line: '#2b3150',
    border: '#6e779c',
    text: '#e9ecf8',
    textMuted: '#a4abc8',
    primary: '#6f8cff',
    primaryHover: '#8aa1ff',
    primaryPressed: '#a6b8ff',
    primarySoft: '#1f2a55',
    onPrimary: '#0a0f2b',
    link: '#9fb3ff',
    focus: '#8aa1ff',
    success: '#4fcf98',
    warning: '#f0b45c',
    danger: '#ff7f9c',
    dangerSurface: '#3a1622',
    favorite: '#f2b544',
    shadow: '#00000066',
    shadowStrong: '#00000099',
  },
};

export const accents: Record<Theme, Record<AccentName, Accent>> = {
  light: {
    blue: { soft: '#e3eaff', strong: '#2443c2' },
    violet: { soft: '#ede7fe', strong: '#5b3cc4' },
    teal: { soft: '#dcf3f1', strong: '#0f6b66' },
    green: { soft: '#e1f3e8', strong: '#1d6b40' },
    amber: { soft: '#fcefd6', strong: '#8a5000' },
    rose: { soft: '#fde6ec', strong: '#b0193f' },
    slate: { soft: '#eef1fb', strong: '#4c5578' },
  },
  dark: {
    blue: { soft: '#1e2a56', strong: '#a9bcff' },
    violet: { soft: '#2b2257', strong: '#c6b6ff' },
    teal: { soft: '#0f3a3a', strong: '#7dd8ce' },
    green: { soft: '#133a26', strong: '#88d8a6' },
    amber: { soft: '#3d2b0e', strong: '#f2c27a' },
    rose: { soft: '#46172a', strong: '#ffa3ba' },
    slate: { soft: '#242a42', strong: '#b8c0de' },
  },
};

export const space = {
  1: '0.25rem',
  2: '0.5rem',
  3: '0.75rem',
  4: '1rem',
  5: '1.25rem',
  6: '1.5rem',
  7: '2rem',
  8: '2.5rem',
  9: '3rem',
};

export const radius = {
  chip: '0.375rem',
  control: '0.625rem',
  card: '1rem',
  round: '999px',
};

export const font = {
  family: "'Inter Variable', system-ui, sans-serif",
  sizeCaption: '0.75rem',
  sizeSmall: '0.8125rem',
  sizeControl: '0.875rem',
  sizeCardTitle: '0.9375rem',
  sizeBody: '1rem',
  sizeSection: '1.125rem',
  sizeHeading: '1.375rem',
  sizeBrand: '1.75rem',
  sizeDisplay: '2.25rem',
  weightRegular: '400',
  weightMedium: '500',
  weightSemibold: '600',
  lineHeight: '1.5',
};

/**
 * Page layout. Media queries can't read CSS variables, so the breakpoints are written in the CSS
 * where they apply: 64rem separates tablets, 48rem phones.
 *
 * The design's desktop frame is 1440 px wide: 80 px margins around 1280 px of content. Real
 * desktop windows are often wider, so the margin grows with the window (80 px at 1440 px) and
 * the content with it, up to `contentWidth`; only beyond that does the page center itself.
 */
export const layout = {
  contentWidth: '110rem',
  pageMargin: 'clamp(2rem, 5.5vw, 6rem)',
  pageMarginTablet: '2rem',
  pageMarginPhone: '1rem',
  /**
   * Project cards are never narrower or wider than this, so a row never stretches them. The
   * maximum lets four cards fill the widest content.
   */
  cardMinWidth: '16.25rem',
  cardMaxWidth: '27.5rem',
  cardGap: '1.25rem',
};

export const motion = {
  durationShort: '120ms',
  durationMedium: '200ms',
  easing: 'cubic-bezier(0.2, 0, 0, 1)',
};

/** Shadows take their color from the theme. */
export const shadow = {
  card: '0 1px 3px var(--color-shadow)',
  raised: '0 6px 16px var(--color-shadow-strong)',
};
