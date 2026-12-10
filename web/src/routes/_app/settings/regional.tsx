// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute } from '@tanstack/react-router';
import { RegionalSection } from '../../../features/settings';

export const Route = createFileRoute('/_app/settings/regional')({
  component: RegionalSection,
});
