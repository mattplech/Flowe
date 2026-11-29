// SPDX-License-Identifier: AGPL-3.0-or-later

import { cleanup } from '@testing-library/react';
import { afterAll, afterEach, beforeAll } from 'vitest';
import { server } from './server';

// A request no test expected fails the test, rather than reaching the network.
beforeAll(() => {
  server.listen({ onUnhandledFrame: 'error' });
});

afterEach(() => {
  cleanup();
  server.resetHandlers();
});

afterAll(() => {
  server.close();
});

// jsdom lays nothing out and has no ResizeObserver; components that measure themselves get one
// that never reports a change.
globalThis.ResizeObserver = class implements ResizeObserver {
  observe() {
    // Nothing is ever resized in jsdom.
  }
  unobserve() {
    // As above.
  }
  disconnect() {
    // As above.
  }
};
