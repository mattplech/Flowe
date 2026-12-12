// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useEffect, useRef, useState, type ReactNode, type RefObject } from 'react';
import {
  Dialog as AriaDialog,
  Menu,
  MenuItem,
  MenuTrigger,
  Popover,
  Separator,
} from 'react-aria-components';
import { limits } from '../../shared/api';
import { count } from '../../shared/lib';
import {
  accentClass,
  ArrowLeftIcon,
  ArrowRightIcon,
  CheckIcon,
  CircleCheckIcon,
  ColorPicker,
  IconButton,
  MoreIcon,
  PaletteIcon,
  PencilIcon,
  SortIcon,
  TrashIcon,
  useMediaQuery,
  type AccentName,
} from '../../shared/ui';

/** A mouse or similar: a precise pointer that can hover, as on desktops. */
const mouseQuery = '(hover: hover) and (pointer: fine)';
import type { BoardColumn } from './api';
import styles from './Board.module.css';
import { useColumnDrag } from './dnd/DragAndDrop';
import { sortModeOptions, type SortMode } from './sorting';

/** What the column menu can do with a column (requirements §8.2). */
export interface ColumnActions {
  /** Saves a new name; resolves to a message when the name was refused, so the field stays open. */
  onRename: (column: BoardColumn, name: string) => Promise<string | undefined>;
  onRecolor: (column: BoardColumn, color: AccentName) => void;
  onMove: (column: BoardColumn, direction: 'left' | 'right') => void;
  onDelete: (column: BoardColumn) => void;
}

/**
 * A column's header: its color (a check for the done column), name and task count, the user's own
 * sort menu, and the column menu for users with ManageColumns (requirements §8.1, §8.2, §8.4). "Rename column" turns the name into
 * a field; Enter or leaving the field saves, Esc cancels. With ManageColumns, dragging the header
 * moves the column; the keyboard uses "Move left" and "Move right" in the menu instead.
 */
export function ColumnHeader({
  column,
  canManage,
  canMoveLeft,
  canMoveRight,
  actions,
  isMovable = false,
  extra,
  sortMode,
  onSortModeChange,
}: {
  column: BoardColumn;
  /** How the user sees the column's tasks; personal, so every member has the menu (§8.4). */
  sortMode: SortMode;
  onSortModeChange: (mode: SortMode) => void;
  canManage: boolean;
  canMoveLeft: boolean;
  canMoveRight: boolean;
  actions: ColumnActions;
  /** Dragging the header moves the column, with ManageColumns (requirements §8.2). */
  isMovable?: boolean;
  /** Buttons before the menu, such as the done column's collapse button. */
  extra?: ReactNode;
}) {
  const headerRef = useRef<HTMLElement>(null);
  const [renaming, setRenaming] = useState(false);
  const hasMouse = useMediaQuery(mouseQuery);
  const [choosingColor, setChoosingColor] = useState(false);

  const onAction = (key: React.Key) => {
    switch (key) {
      case 'rename':
        setRenaming(true);
        break;
      case 'color':
        setChoosingColor(true);
        break;
      case 'left':
      case 'right':
        actions.onMove(column, key);
        break;
      case 'delete':
        actions.onDelete(column);
        break;
    }
  };

  return (
    <DraggableHeader columnId={column.id} isMovable={isMovable} headerRef={headerRef}>
      {column.isDone ? (
        <CircleCheckIcon size={16} className={styles.doneIcon} aria-hidden />
      ) : (
        <span className={clsx(styles.dot, accentClass(column.color))} aria-hidden />
      )}
      {renaming ? (
        <ColumnNameField
          column={column}
          onSave={(name, opened) => actions.onRename(opened, name)}
          onClose={() => {
            setRenaming(false);
          }}
        />
      ) : (
        <h2 className={styles.columnName}>
          {canManage && hasMouse ? (
            // With a mouse, the name is a control: double-clicking it, or Enter or Space while it
            // has focus, renames the column, like the menu's "Rename column" (requirements §8.2).
            <span
              role="button"
              tabIndex={0}
              title="Double-click to rename"
              className={styles.nameControl}
              onDoubleClick={() => {
                setRenaming(true);
              }}
              onKeyDown={(event) => {
                if (event.key === 'Enter' || event.key === ' ') {
                  event.preventDefault();
                  setRenaming(true);
                }
              }}
            >
              <bdi>{column.name}</bdi>
            </span>
          ) : (
            <bdi>{column.name}</bdi>
          )}
        </h2>
      )}
      <span className={styles.count} title={count(column.taskCount, 'task')}>
        {column.taskCount}
      </span>
      <span className={styles.spacer} />
      {extra}
      <SortMenu column={column} mode={sortMode} onChange={onSortModeChange} />
      {canManage && (
        <MenuTrigger>
          <IconButton aria-label={`Options for column ${column.name}`}>
            <MoreIcon size={16} />
          </IconButton>
          <Popover placement="bottom end" className={clsx(styles.menuPopover)}>
            <Menu className={clsx(styles.menu)} onAction={onAction}>
              <MenuItem id="rename" textValue="Rename column" className={clsx(styles.menuItem)}>
                <PencilIcon size={16} aria-hidden />
                Rename column
              </MenuItem>
              {!column.isDone && (
                <MenuItem id="color" textValue="Change color" className={clsx(styles.menuItem)}>
                  <PaletteIcon size={16} aria-hidden />
                  Change color
                </MenuItem>
              )}
              {canMoveLeft && (
                <MenuItem id="left" textValue="Move left" className={clsx(styles.menuItem)}>
                  <ArrowLeftIcon size={16} aria-hidden />
                  Move left
                </MenuItem>
              )}
              {canMoveRight && (
                <MenuItem id="right" textValue="Move right" className={clsx(styles.menuItem)}>
                  <ArrowRightIcon size={16} aria-hidden />
                  Move right
                </MenuItem>
              )}
              {!column.isDone && <Separator className={clsx(styles.menuSeparator)} />}
              {!column.isDone && (
                <MenuItem
                  id="delete"
                  textValue="Delete column"
                  className={clsx(styles.menuItem, styles.danger)}
                >
                  <TrashIcon size={16} aria-hidden />
                  Delete column
                </MenuItem>
              )}
            </Menu>
          </Popover>
        </MenuTrigger>
      )}
      <Popover
        triggerRef={headerRef}
        isOpen={choosingColor}
        onOpenChange={setChoosingColor}
        placement="bottom start"
        className={clsx(styles.menuPopover)}
      >
        <AriaDialog
          aria-label={`Color of column ${column.name}`}
          className={clsx(styles.colorDialog)}
        >
          <ColorPicker
            label="Column color"
            value={column.color}
            onChange={(color) => {
              setChoosingColor(false);
              actions.onRecolor(column, color);
            }}
          />
        </AriaDialog>
      </Popover>
    </DraggableHeader>
  );
}

/**
 * The sort button and its menu of sort modes, with the one in use checked (requirements §8.4).
 * The button is highlighted while the column is sorted.
 */
function SortMenu({
  column,
  mode,
  onChange,
}: {
  column: BoardColumn;
  mode: SortMode;
  onChange: (mode: SortMode) => void;
}) {
  return (
    <MenuTrigger>
      <IconButton
        aria-label={`Sort column ${column.name}`}
        className={clsx(mode !== 'manual' && styles.sorted)}
      >
        <SortIcon size={16} />
      </IconButton>
      <Popover placement="bottom end" className={clsx(styles.menuPopover)}>
        <Menu
          className={clsx(styles.menu)}
          selectionMode="single"
          disallowEmptySelection
          selectedKeys={[mode]}
          onSelectionChange={(keys) => {
            const [selected] = keys === 'all' ? [] : [...keys];
            if (selected !== undefined && selected !== mode) {
              onChange(selected as SortMode);
            }
          }}
        >
          {sortModeOptions.map((option) => (
            <MenuItem
              key={option.mode}
              id={option.mode}
              textValue={option.label}
              className={clsx(styles.menuItem)}
            >
              {({ isSelected }) => (
                <>
                  <span className={styles.menuCheck}>
                    {isSelected && <CheckIcon size={16} aria-hidden />}
                  </span>
                  {option.label}
                </>
              )}
            </MenuItem>
          ))}
        </Menu>
      </Popover>
    </MenuTrigger>
  );
}

/**
 * The header element, which reads dnd-kit's state when the column can be dragged by it. Its content
 * is passed in, so when dnd-kit's state changes during a drag only this shell re-renders.
 */
function DraggableHeader({
  columnId,
  isMovable,
  headerRef,
  children,
}: {
  columnId: string;
  isMovable: boolean;
  headerRef: RefObject<HTMLElement | null>;
  children: ReactNode;
}) {
  const { setNode, props } = useColumnDrag(columnId, !isMovable);
  return (
    <header
      ref={(element) => {
        headerRef.current = element;
        setNode(element);
      }}
      {...(isMovable ? props : {})}
      className={clsx(styles.columnHeader, isMovable && styles.movableHeader)}
    >
      {children}
    </header>
  );
}

/** The column's name as a field, while it is renamed. */
function ColumnNameField({
  column,
  onSave,
  onClose,
}: {
  column: BoardColumn;
  /** Saves the name, as a change of the column as it was when renaming started (requirements §9.1). */
  onSave: (name: string, opened: BoardColumn) => Promise<string | undefined>;
  onClose: () => void;
}) {
  // The column as it was when renaming started: its version makes a change someone else saved
  // meanwhile a conflict, even if the board has been loaded again since.
  const [opened] = useState(column);
  const [name, setName] = useState(column.name);
  const [error, setError] = useState<string>();
  const [saving, setSaving] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);
  const errorId = `column-name-error-${column.id}`;

  // The field replaces the name the user just chose to edit, so it takes the focus.
  useEffect(() => {
    inputRef.current?.focus();
    inputRef.current?.select();
  }, []);

  const save = async () => {
    if (saving) {
      return;
    }
    const trimmed = name.trim();
    if (trimmed === opened.name) {
      onClose();
      return;
    }
    if (trimmed === '') {
      setError('A column needs a name.');
      return;
    }
    setSaving(true);
    const refusal = await onSave(trimmed, opened);
    setSaving(false);
    if (refusal === undefined) {
      onClose();
    } else {
      setError(refusal);
    }
  };

  return (
    <span className={styles.nameField}>
      <input
        ref={inputRef}
        aria-label="Column name"
        aria-invalid={error !== undefined}
        aria-describedby={error === undefined ? undefined : errorId}
        className={styles.nameInput}
        value={name}
        maxLength={limits.ColumnChanges.name.maxLength}
        onChange={(event) => {
          setName(event.currentTarget.value);
          setError(undefined);
        }}
        onKeyDown={(event) => {
          if (event.key === 'Enter') {
            event.preventDefault();
            void save();
          } else if (event.key === 'Escape') {
            event.preventDefault();
            onClose();
          }
        }}
        onBlur={() => void save()}
      />
      {error !== undefined && (
        <span id={errorId} role="alert" className={styles.nameError}>
          {error}
        </span>
      )}
    </span>
  );
}
