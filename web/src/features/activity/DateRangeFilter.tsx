// SPDX-License-Identifier: AGPL-3.0-or-later

import { today, type CalendarDate } from '@internationalized/date';
import clsx from 'clsx';
import { useId, useState } from 'react';
import {
  Button as AriaButton,
  Dialog as AriaDialog,
  DialogTrigger,
  ListBox,
  ListBoxItem,
  Popover,
  Separator,
  type Selection,
} from 'react-aria-components';
import { useRegionalSettings } from '../../shared/lib';
import { Button, ChevronDownIcon, CircleCheckIcon, DateField } from '../../shared/ui';
import styles from './Activity.module.css';
import { daysOf, presetLabels, rangeLabel, type DateRange, type PresetRange } from './filters';

/**
 * The date range filter on desktops (requirements §10.1): a button showing the range, opening a
 * menu of the presets and "Custom range…", whose two days are applied together.
 */
export function DateRangeFilter({
  range,
  onChange,
}: {
  range: DateRange;
  onChange: (range: DateRange) => void;
}) {
  const regional = useRegionalSettings();
  const [isOpen, setOpen] = useState(false);
  return (
    <DialogTrigger isOpen={isOpen} onOpenChange={setOpen}>
      <AriaButton
        className={clsx(styles.rangeButton, range.kind !== 'any' && styles.rangeButtonActive)}
        aria-label={`Date range: ${rangeLabel(range, regional)}`}
      >
        <span className={clsx(styles.rangeValue)}>{rangeLabel(range, regional)}</span>
        <ChevronDownIcon size={16} aria-hidden className={clsx(styles.chevron)} />
      </AriaButton>
      <Popover className={clsx(styles.rangePopover)} placement="bottom end">
        <AriaDialog aria-label="Date range" className={clsx(styles.rangeDialog)}>
          <DateRangeOptions
            range={range}
            onChange={(next) => {
              onChange(next);
              setOpen(false);
            }}
          />
        </AriaDialog>
      </Popover>
    </DialogTrigger>
  );
}

const presets: PresetRange[] = ['any', 'today', 'last7', 'last30'];

/**
 * The presets and "Custom range…", in the desktop's menu and in the phone's filter sheet. A preset
 * applies at once; the custom range opens its two days, applied with "Apply".
 */
export function DateRangeOptions({
  range,
  onChange,
  showLabel = false,
}: {
  range: DateRange;
  onChange: (range: DateRange) => void;
  /** In the phone's sheet, "Date range" is shown above the options, like the other filters' labels. */
  showLabel?: boolean;
}) {
  const regional = useRegionalSettings();
  const [custom, setCustom] = useState(range.kind === 'custom');
  const labelId = useId();
  const selected = custom ? 'custom' : range.kind;
  const select = (keys: Selection) => {
    const key = keys === 'all' ? undefined : [...keys][0];
    if (key === 'custom') {
      setCustom(true);
    } else if (typeof key === 'string' && key !== 'custom') {
      setCustom(false);
      onChange({ kind: key as PresetRange });
    }
  };
  const item = (id: PresetRange | 'custom', label: string) => (
    <ListBoxItem id={id} textValue={label} className={clsx(styles.rangeItem)}>
      {({ isSelected }) => (
        <>
          <span className={clsx(styles.rangeCheck)} aria-hidden>
            {isSelected && <CircleCheckIcon size={16} />}
          </span>
          {label}
        </>
      )}
    </ListBoxItem>
  );
  // Without days of its own, the custom range starts with the month so far, as the design shows it.
  const current = today(regional.timeZone);
  const days = daysOf(range, regional.timeZone) ?? { from: current.set({ day: 1 }), to: current };
  return (
    <div className={clsx(styles.rangeOptions)}>
      {showLabel && (
        <span id={labelId} className={clsx(styles.rangeLabel)}>
          Date range
        </span>
      )}
      <ListBox
        {...(showLabel ? { 'aria-labelledby': labelId } : { 'aria-label': 'Date range' })}
        selectionMode="single"
        disallowEmptySelection
        selectedKeys={[selected]}
        onSelectionChange={select}
        className={clsx(styles.rangeList)}
      >
        {presets.map((preset) => item(preset, presetLabels[preset]))}
        <Separator className={clsx(styles.rangeSeparator)} />
        {item('custom', 'Custom range…')}
      </ListBox>
      {custom && (
        <CustomRange
          initialFrom={days.from}
          initialTo={days.to}
          onApply={(from, to) => {
            onChange({ kind: 'custom', from, to });
          }}
        />
      )}
    </div>
  );
}

/** Two days, both included, in the user's time zone; the last can't be before the first. */
function CustomRange({
  initialFrom,
  initialTo,
  onApply,
}: {
  initialFrom: CalendarDate | null;
  initialTo: CalendarDate | null;
  onApply: (from: CalendarDate, to: CalendarDate) => void;
}) {
  const [from, setFrom] = useState(initialFrom);
  const [to, setTo] = useState(initialTo);
  const isReversed = from !== null && to !== null && to.compare(from) < 0;
  return (
    <div className={clsx(styles.customRange)}>
      <div className={clsx(styles.customDays)}>
        <DateField label="From" value={from} onChange={setFrom} />
        <DateField label="To" value={to} onChange={setTo} />
      </div>
      <p
        className={clsx(styles.customNote, isReversed && styles.customError)}
        role={isReversed ? 'alert' : undefined}
      >
        {isReversed
          ? 'The last day can’t be before the first.'
          : 'Both days included, in your time zone.'}
      </p>
      <Button
        isDisabled={from === null || to === null || isReversed}
        onPress={() => {
          if (from !== null && to !== null) {
            onApply(from, to);
          }
        }}
      >
        Apply
      </Button>
    </div>
  );
}
