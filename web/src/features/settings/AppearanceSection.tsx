// SPDX-License-Identifier: AGPL-3.0-or-later

import {
  applyAppearance,
  useAppearance,
  type CardDensity,
  type ReduceMotion,
  type Theme,
} from '../../shared/lib';
import { RadioCards, type RadioCard } from '../../shared/ui';
import { SectionHeading, SettingsCard } from './SettingsPage';

const themes: RadioCard<Theme>[] = [
  { id: 'system', label: 'System', description: 'Follows your device’s light or dark setting.' },
  { id: 'light', label: 'Light' },
  { id: 'dark', label: 'Dark' },
];

const densities: RadioCard<CardDensity>[] = [
  {
    id: 'comfortable',
    label: 'Comfortable',
    description: 'More room around the contents of each card.',
  },
  { id: 'compact', label: 'Compact', description: 'Smaller cards, so more fit on the screen.' },
];

const motions: RadioCard<ReduceMotion>[] = [
  { id: 'system', label: 'System', description: 'Follows your device’s setting.' },
  { id: 'on', label: 'On', description: 'Cards and dialogs move without gliding or swinging.' },
  { id: 'off', label: 'Off' },
];

/**
 * Appearance (requirements §13.3): theme, card density and reduced motion. Each choice applies at
 * once, without a Save button, and only on this device: it stays in the browser and never reaches
 * the server.
 */
export function AppearanceSection() {
  const appearance = useAppearance();

  return (
    <>
      <SectionHeading
        title="Appearance"
        description="Changes apply at once, on this device only."
      />
      <SettingsCard title="Theme">
        <RadioCards
          label="Theme"
          hideLabel
          options={themes}
          value={appearance.theme}
          onChange={(theme) => {
            applyAppearance({ ...appearance, theme });
          }}
        />
      </SettingsCard>
      <SettingsCard title="Card density">
        <RadioCards
          label="Card density"
          hideLabel
          options={densities}
          value={appearance.cardDensity}
          onChange={(cardDensity) => {
            applyAppearance({ ...appearance, cardDensity });
          }}
        />
      </SettingsCard>
      <SettingsCard title="Reduce motion">
        <RadioCards
          label="Reduce motion"
          hideLabel
          options={motions}
          value={appearance.reduceMotion}
          onChange={(reduceMotion) => {
            applyAppearance({ ...appearance, reduceMotion });
          }}
        />
      </SettingsCard>
    </>
  );
}
