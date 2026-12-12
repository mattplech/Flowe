// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { createPortal } from 'react-dom';
import { Button, CloseIcon, IconButton } from '../../shared/ui';
import type { BoardColumn } from './api';
import { useDragState } from './dnd/dragStore';
import { sortModeOptions, type SortMode } from './sorting';
import styles from './SortNotice.module.css';

function dismiss() {
  useDragState.setState({ sortNoticeColumnId: null });
}

/**
 * The popup after a card was dragged within a sorted column (requirements §8.4): the move changed
 * nothing, because reordering needs manual sorting, and "Switch to manual" switches the column.
 * It stays until it is answered or closed, or the next drag starts; screen readers hear it as a
 * status, like the "Undo" popups it sits with at the bottom of the window.
 */
export function SortNotice({
  column,
  mode,
  onSwitchToManual,
}: {
  column: BoardColumn;
  mode: SortMode;
  onSwitchToManual: () => void;
}) {
  const label = sortModeOptions.find((option) => option.mode === mode)?.label ?? 'Manual';
  return createPortal(
    <div className={clsx(styles.region)} data-react-aria-top-layer="true">
      <div role="status" className={clsx(styles.popup)}>
        <span className={clsx(styles.message)}>
          “<bdi>{column.name}</bdi>” is sorted: {label}. To reorder its cards, switch it to manual
          sorting.
        </span>
        <Button
          variant="quiet"
          onPress={() => {
            dismiss();
            onSwitchToManual();
          }}
        >
          Switch to manual
        </Button>
        <IconButton aria-label="Close" onPress={dismiss}>
          <CloseIcon size={16} />
        </IconButton>
      </div>
    </div>,
    document.body,
  );
}
