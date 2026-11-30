// SPDX-License-Identifier: AGPL-3.0-or-later

import babel from '@rolldown/plugin-babel';
import react, { reactCompilerPreset } from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

// The prototype uses the web app's React Compiler set-up, so that rendering costs match the app's.
// It reads the web app's design tokens and shared components (tags, avatars) directly, so cards
// look like and cost what they will in the app. Those files import their packages from
// web/node_modules; deduplication makes them use the prototype's single copy of React and clsx.
export default defineConfig({
  plugins: [react(), babel({ presets: [reactCompilerPreset()] })],
  resolve: { dedupe: ['react', 'react-dom', 'clsx', 'lucide-react'] },
  server: {
    port: 5174,
    strictPort: true,
    fs: { allow: ['.', '../../web/src/shared'] },
  },
  build: { chunkSizeWarningLimit: 1000 },
  preview: { port: 4173, strictPort: true },
  test: { environment: 'node', include: ['src/**/*.test.ts'] },
});
