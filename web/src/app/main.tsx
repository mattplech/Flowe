// SPDX-License-Identifier: AGPL-3.0-or-later

import '@fontsource-variable/inter';
import '../shared/tokens/tokens.gen.css';
import './global.css';
import { QueryClientProvider } from '@tanstack/react-query';
import { RouterProvider } from '@tanstack/react-router';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { restoreAppearance } from '../shared/lib';
import { createQueryClient } from './queryClient';
import { createAppRouter } from './router';

// The theme this browser last showed, so the first paint doesn't flash the system's.
restoreAppearance();

const container = document.getElementById('root');
if (container === null) {
  throw new Error('index.html has no element with the ID "root".');
}

const queryClient = createQueryClient(() => {
  void router.navigate({ to: '/sign-in', search: { returnUrl: router.state.location.href } });
});
const router = createAppRouter(queryClient);

createRoot(container).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>
  </StrictMode>,
);
