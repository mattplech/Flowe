// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute } from '@tanstack/react-router';
import { ProfileSection } from '../../../features/settings';

export const Route = createFileRoute('/_app/settings/profile')({
  component: ProfileSection,
});
