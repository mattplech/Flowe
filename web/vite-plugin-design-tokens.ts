// SPDX-License-Identifier: AGPL-3.0-or-later

import { writeFileSync } from 'node:fs';
import type { Plugin } from 'vite';
import {
  font,
  motion,
  palettes,
  radius,
  shadow,
  space,
  type Palette,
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

export function tokensCss(): string {
  return [
    '/* Generated from src/shared/tokens/tokens.ts by vite-plugin-design-tokens.ts. Do not edit it by hand. */',
    '',
    ':root {',
    '  color-scheme: light dark;',
    ...colors(palettes.light),
    ...variables('space', space),
    ...variables('radius', radius),
    ...variables('font', font),
    ...variables('motion', motion),
    ...variables('shadow', shadow),
    '}',
    '',
    '@media (prefers-color-scheme: dark) {',
    '  :root {',
    ...colors(palettes.dark).map((line) => `  ${line}`),
    '  }',
    '}',
    '',
  ].join('\n');
}

function colors(palette: Palette): string[] {
  return variables('color', palette);
}

function variables(group: string, values: object): string[] {
  return Object.entries(values).map(
    ([name, value]) => `  --${group}-${kebabCase(name)}: ${String(value)};`,
  );
}

function kebabCase(name: string): string {
  return name.replace(/[A-Z]/g, (letter) => `-${letter.toLowerCase()}`);
}
