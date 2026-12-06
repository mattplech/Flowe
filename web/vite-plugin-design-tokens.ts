// SPDX-License-Identifier: AGPL-3.0-or-later

import { writeFileSync } from 'node:fs';
import type { Plugin } from 'vite';
import {
  accents,
  font,
  layout,
  motion,
  palettes,
  priorities,
  radius,
  shadow,
  space,
  type Theme,
} from './src/shared/tokens/tokens.ts';

const output = 'src/shared/tokens/tokens.gen.css';

/**
 * Writes the design tokens as CSS variables whenever Vite starts, like the router plugin writes its
 * route tree. The file is committed and compared in CI. A static file, rather than styles injected
 * at runtime, costs nothing when the page loads.
 */
export function designTokens(): Plugin {
  return {
    name: 'flowe-design-tokens',
    buildStart() {
      writeFileSync(output, tokensCss());
    },
  };
}

/**
 * The light theme is the default. The dark theme applies when the system asks for it, unless the
 * page is set to light, or whenever the page is set to dark: `data-theme` on the root element is
 * how the user's own choice of theme (requirements §13.3) overrides the system.
 */
export function tokensCss(): string {
  return [
    '/* Generated from src/shared/tokens/tokens.ts by vite-plugin-design-tokens.ts. Do not edit it by hand. */',
    '',
    ':root {',
    '  color-scheme: light;',
    ...colors('light'),
    ...variables('space', space),
    ...variables('radius', radius),
    ...variables('font', font),
    ...variables('layout', layout),
    ...variables('motion', motion),
    ...variables('shadow', shadow),
    '}',
    '',
    '@media (prefers-color-scheme: dark) {',
    "  :root:not([data-theme='light']) {",
    '    color-scheme: dark;',
    ...colors('dark').map((line) => `  ${line}`),
    '  }',
    '}',
    '',
    ":root[data-theme='dark'] {",
    '  color-scheme: dark;',
    ...colors('dark'),
    '}',
    '',
  ].join('\n');
}

function colors(theme: Theme): string[] {
  return [
    ...variables('color', palettes[theme]),
    ...Object.entries(accents[theme]).flatMap(([name, accent]) =>
      variables(`accent-${name}`, accent),
    ),
    ...variables('priority', priorities[theme]),
  ];
}

function variables(group: string, values: object): string[] {
  return Object.entries(values).map(
    ([name, value]) => `  --${group}-${kebabCase(name)}: ${String(value)};`,
  );
}

function kebabCase(name: string): string {
  return name.replace(/[A-Z]/g, (letter) => `-${letter.toLowerCase()}`);
}
