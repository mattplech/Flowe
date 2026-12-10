// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useState } from 'react';
import {
  Button as AriaButton,
  ComboBox,
  Input,
  Label,
  ListBox,
  ListBoxItem,
  Popover,
  Text,
} from 'react-aria-components';
import { CheckIcon, ChevronDownIcon } from './icons';
import styles from './ComboBoxField.module.css';

export interface ComboBoxOption {
  id: string;
  label: string;
}

/**
 * A labelled choice from a long list, such as time zones, narrowed by typing (requirements §13.3).
 * Typing filters the options by every word typed, in any order; choosing one, or leaving the field,
 * shows the chosen option's label again.
 */
export function ComboBoxField({
  label,
  description,
  options,
  value,
  onChange,
}: {
  label: string;
  description?: string;
  options: readonly ComboBoxOption[];
  value: string;
  onChange: (value: string) => void;
}) {
  const selected = options.find((option) => option.id === value);
  const [input, setInput] = useState(selected?.label ?? value);
  const [filtering, setFiltering] = useState(false);
  const words = input
    .toLocaleLowerCase()
    .split(/[\s/_]+/u)
    .filter(Boolean);
  const shown = filtering
    ? options.filter((option) => {
        const text = option.label.toLocaleLowerCase().replaceAll('_', ' ');
        return words.every((word) => text.includes(word));
      })
    : options;

  return (
    <ComboBox
      className={clsx(styles.field)}
      items={shown}
      value={value}
      inputValue={input}
      menuTrigger="focus"
      onInputChange={(text) => {
        setInput(text);
        setFiltering(true);
      }}
      onChange={(key) => {
        const option = options.find((candidate) => candidate.id === key);
        if (option !== undefined) {
          setInput(option.label);
          setFiltering(false);
          if (option.id !== value) {
            onChange(option.id);
          }
        }
      }}
      onOpenChange={(isOpen) => {
        // Closing without a choice brings back the current option.
        if (!isOpen) {
          setInput(selected?.label ?? value);
          setFiltering(false);
        }
      }}
    >
      <Label className={clsx(styles.label)}>{label}</Label>
      <div className={styles.control}>
        <Input className={clsx(styles.input)} />
        <AriaButton className={clsx(styles.button)}>
          <ChevronDownIcon size={16} />
        </AriaButton>
      </div>
      {description !== undefined && (
        <Text slot="description" className={styles.description}>
          {description}
        </Text>
      )}
      <Popover className={clsx(styles.popover)} placement="bottom start">
        <ListBox className={clsx(styles.list)}>
          {(option: ComboBoxOption) => (
            <ListBoxItem id={option.id} textValue={option.label} className={clsx(styles.item)}>
              {({ isSelected }) => (
                <>
                  <span>{option.label}</span>
                  {isSelected && <CheckIcon size={16} />}
                </>
              )}
            </ListBoxItem>
          )}
        </ListBox>
      </Popover>
    </ComboBox>
  );
}
