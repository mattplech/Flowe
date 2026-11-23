// SPDX-License-Identifier: AGPL-3.0-or-later

import { RouterProvider } from '@tanstack/react-router';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { createAppRouter } from './router';
import './global.css';

const container = document.getElementById('root');
if (container === null) {
  throw new Error('index.html has no element with the ID "root".');
}

createRoot(container).render(
  <StrictMode>
    <RouterProvider router={createAppRouter()} />
  </StrictMode>,
);
