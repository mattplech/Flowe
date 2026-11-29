// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute } from '@tanstack/react-router';
import { HomePage } from '../../features/projects';

export const Route = createFileRoute('/_app/')({ component: HomePage });
