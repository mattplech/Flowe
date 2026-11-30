// SPDX-License-Identifier: AGPL-3.0-or-later

import '@fontsource-variable/inter';
import '../../../web/src/shared/tokens/tokens.gen.css';
import './styles.css';
import { MotionConfig } from 'motion/react';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './App.tsx';
import { loadBoard } from './boardStore.ts';
import { isVirtualized } from './config.ts';
import { generateBoard } from './data.ts';
import { setAnchorAtPointer, setReducedMotion } from './dragController.ts';
import { adapter, config } from './settings.ts';

const { tasks, columns } = generateBoard(config.columns, (spec) =>
  isVirtualized(spec, config.threshold),
);
loadBoard(tasks, columns);
setReducedMotion(config.reducedMotion);
setAnchorAtPointer(config.anchor === 'pointer');
if (config.reducedMotion) document.documentElement.dataset['reducedMotion'] = '';

const root = document.getElementById('root');
if (root) {
  createRoot(root).render(
    <StrictMode>
      <MotionConfig reducedMotion={config.reducedMotion ? 'always' : 'never'}>
        <adapter.Provider>
          <App />
        </adapter.Provider>
      </MotionConfig>
    </StrictMode>,
  );
}
