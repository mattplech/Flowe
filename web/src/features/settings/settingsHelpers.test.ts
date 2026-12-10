// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { squareWithin } from './AvatarCropDialog';
import { offsetMinutes, timeZoneOptions } from './timeZones';

describe('the square an avatar is cut from', () => {
  it('rounds to whole pixels and makes the area square', () => {
    expect(squareWithin({ x: 10.4, y: 20.6, width: 199.6, height: 200.2 }, 800, 600)).toEqual({
      x: 10,
      y: 21,
      size: 200,
    });
  });

  it('stays inside the image when rounding would leave it', () => {
    expect(squareWithin({ x: 600.6, y: 0, width: 200, height: 200 }, 800, 600)).toEqual({
      x: 600,
      y: 0,
      size: 200,
    });
  });
});

describe('the time zones to choose from', () => {
  const winter = new Date('2026-12-08T12:00:00Z');

  it('names each zone with its current offset', () => {
    const options = timeZoneOptions('Europe/Prague', winter);
    expect(options.find((option) => option.id === 'Europe/Prague')?.label).toBe(
      'Europe/Prague (UTC+01:00)',
    );
    expect(options.find((option) => option.id === 'UTC')?.label).toBe('UTC (UTC+00:00)');
  });

  it('orders the zones from west to east', () => {
    const offsets = timeZoneOptions('UTC', winter).map((option) =>
      offsetMinutes(option.id, winter),
    );
    expect(offsets).toEqual([...offsets].sort((a, b) => a - b));
  });

  it('reads offsets with minutes, behind and ahead of UTC', () => {
    expect(offsetMinutes('Asia/Kolkata', winter)).toBe(330);
    expect(offsetMinutes('America/New_York', winter)).toBe(-300);
  });
});
