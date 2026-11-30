// SPDX-License-Identifier: AGPL-3.0-or-later

import { readConfig } from './config.ts';
import type { DndAdapter } from './dnd/adapter.ts';
import { coreAdapter } from './dnd/coreAdapter.tsx';
import { reactAdapter } from './dnd/reactAdapter.tsx';

// Read once at start-up; changing a setting reloads the page with a new address.
export const config = readConfig(
  window.location.search,
  window.matchMedia('(prefers-reduced-motion: reduce)').matches,
);

// Fixed for the page's lifetime, so components call the same hooks on every render.
export const adapter: DndAdapter = config.library === 'react' ? reactAdapter : coreAdapter;
