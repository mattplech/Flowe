// SPDX-License-Identifier: AGPL-3.0-or-later

import babel from '@rolldown/plugin-babel';
import { tanstackRouter } from '@tanstack/router-plugin/vite';
import react, { reactCompilerPreset } from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';
import { designTokens } from './vite-plugin-design-tokens.ts';

// The backend while developing (CONTRIBUTING.md). In production one origin serves everything
// (requirements §4.3), so the dev server forwards the paths the server answers itself.
const backend = 'http://localhost:5080';

export default defineConfig({
  plugins: [
    designTokens(),
    tanstackRouter({
      target: 'react',
      autoCodeSplitting: true,
      routesDirectory: './src/routes',
      generatedRouteTree: './src/app/routeTree.gen.ts',
    }),
    react(),
    babel({ presets: [reactCompilerPreset()] }),
  ],
  build: {
    // Nothing is inlined as a data: URL: the Content Security Policy allows fonts only from Flowe itself.
    assetsInlineLimit: 0,
  },
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': backend,
      '/hubs': { target: backend, ws: true },
      '/mcp': backend,
      '/oauth': backend,
      '/.well-known': backend,
      '/health': backend,
    },
  },
  test: {
    environment: 'jsdom',
    include: ['src/**/*.test.{ts,tsx}'],
    setupFiles: ['src/shared/testing/setup.ts'],
  },
});
