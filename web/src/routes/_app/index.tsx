// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute } from '@tanstack/react-router';
import { StartPage } from '../../features/shell';

export const Route = createFileRoute('/_app/')({ component: StartPage });
