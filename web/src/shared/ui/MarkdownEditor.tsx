// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useEffect, useRef, useState, type ReactNode } from 'react';
import { FieldError, Label, TextArea, TextField, Toolbar } from 'react-aria-components';
import { FilterTabs } from './FilterTabs';
import { BulletedListIcon, ChecklistIcon, CodeIcon, LinkIcon, NumberedListIcon } from './icons';
import styles from './MarkdownEditor.module.css';
import {
  applyMarkdownCommand,
  commandForKey,
  markdownCommands,
  type MarkdownCommand,
  type MarkdownCommandInfo,
  type TextEdit,
} from './markdownCommands';
import { MarkdownPreview } from './MarkdownPreview';
import { phoneQuery, useMediaQuery } from './useMediaQuery';

/** Text styles show as letters in their style, as in the design; the others as icons. */
const icons: Record<MarkdownCommand, ReactNode> = {
  bold: <span className={clsx(styles.glyph, styles.bold)}>B</span>,
  italic: <span className={clsx(styles.glyph, styles.italic)}>I</span>,
  heading: <span className={clsx(styles.glyph, styles.heading)}>H</span>,
  bulletedList: <BulletedListIcon size={16} />,
  numberedList: <NumberedListIcon size={16} />,
  checklist: <ChecklistIcon size={16} />,
  link: <LinkIcon size={16} />,
  code: <CodeIcon size={16} />,
};

/** A separator follows these buttons, grouping text styles, lists, and links with code. */
const groupEnds = new Set<MarkdownCommand>(['heading', 'checklist']);

type Mode = 'write' | 'preview';

const modes: { id: Mode; label: string }[] = [
  { id: 'write', label: 'Write' },
  { id: 'preview', label: 'Preview' },
];

export interface MarkdownEditorProps {
  label: string;
  /** The field's name in the request, under which a {@link Form} shows the server's errors. */
  name: string;
  value: string;
  onChange: (value: string) => void;
  placeholder?: string;
  maxLength?: number;
}

/**
 * A Markdown field (requirements §8.3, ADR 0022): a plain text area with a Preview tab and a
 * toolbar whose buttons insert Markdown, each with its usual keyboard shortcut. On phones the
 * toolbar isn't part of the field: while the text area has focus and the on-screen keyboard is
 * open, it sits above the keyboard, scrolls sideways and ends with "Done", which closes the keyboard.
 */
export function MarkdownEditor({
  label,
  name,
  value,
  onChange,
  placeholder,
  maxLength,
}: MarkdownEditorProps) {
  const [mode, setMode] = useState<Mode>('write');
  const [focused, setFocused] = useState(false);
  const area = useRef<HTMLTextAreaElement>(null);
  const isPhone = useMediaQuery(phoneQuery);

  const run = (command: MarkdownCommand) => {
    const element = area.current;
    if (element === null) {
      return;
    }
    const edit = applyMarkdownCommand(
      { value, start: element.selectionStart, end: element.selectionEnd },
      command,
    );
    applyEdit(element, value, edit, onChange);
  };

  return (
    <TextField
      name={name}
      value={value}
      onChange={onChange}
      className={clsx(styles.field)}
      {...(maxLength === undefined ? {} : { maxLength })}
    >
      <div className={clsx(styles.header)}>
        <Label className={clsx(styles.label)}>{label}</Label>
        <FilterTabs aria-label={`${label} view`} tabs={modes} value={mode} onChange={setMode} />
      </div>
      <div className={clsx(styles.editor, mode === 'preview' && styles.hidden)}>
        {!isPhone && (
          <MarkdownToolbar label={label} onCommand={run} className={clsx(styles.toolbar)} />
        )}
        <TextArea
          ref={area}
          className={clsx(styles.area)}
          {...(placeholder === undefined ? {} : { placeholder })}
          onFocus={() => {
            setFocused(true);
          }}
          onBlur={() => {
            setFocused(false);
          }}
          onKeyDown={(event) => {
            const command = commandForKey(event);
            if (command !== undefined) {
              event.preventDefault();
              run(command);
            }
          }}
        />
      </div>
      {mode === 'preview' && (
        <div className={clsx(styles.preview)}>
          {value.trim() === '' ? (
            <p className={clsx(styles.empty)}>Nothing to preview yet.</p>
          ) : (
            <MarkdownPreview markdown={value} />
          )}
        </div>
      )}
      <FieldError className={clsx(styles.error)} />
      {isPhone && focused && mode === 'write' && (
        <KeyboardToolbar
          label={label}
          onCommand={run}
          onDone={() => {
            area.current?.blur();
          }}
        />
      )}
    </TextField>
  );
}

/** Replaces the edited part of the text, then selects what the command leaves selected. */
function applyEdit(
  element: HTMLTextAreaElement,
  value: string,
  edit: TextEdit,
  onChange: (value: string) => void,
) {
  onChange(value.slice(0, edit.start) + edit.text + value.slice(edit.end));
  element.focus();
  requestAnimationFrame(() => {
    element.setSelectionRange(edit.selectionStart, edit.selectionEnd);
  });
}

const isApple = /Mac|iPhone|iPad/.test(globalThis.navigator.userAgent);

function shortcutOf(info: MarkdownCommandInfo): string {
  const key = info.key.toUpperCase();
  return isApple ? `${info.shift ? '⇧' : ''}⌘${key}` : `Ctrl+${info.shift ? 'Shift+' : ''}${key}`;
}

/** The buttons never take the focus, so the text area keeps its selection, and on phones its keyboard. */
function MarkdownToolbar({
  label,
  onCommand,
  className,
  children,
}: {
  label: string;
  onCommand: (command: MarkdownCommand) => void;
  className?: string | undefined;
  children?: ReactNode;
}) {
  return (
    <Toolbar aria-label={`${label} formatting`} className={clsx(className)}>
      {markdownCommands.map((info) => (
        <span key={info.command} className={clsx(styles.item)}>
          <button
            type="button"
            className={clsx(styles.tool)}
            aria-label={info.label}
            title={`${info.label} (${shortcutOf(info)})`}
            onPointerDown={(event) => {
              event.preventDefault();
            }}
            onMouseDown={(event) => {
              event.preventDefault();
            }}
            onClick={() => {
              onCommand(info.command);
            }}
          >
            {icons[info.command]}
          </button>
          {groupEnds.has(info.command) && <span className={clsx(styles.separator)} aria-hidden />}
        </span>
      ))}
      {children}
    </Toolbar>
  );
}

/**
 * The phone's toolbar, docked above the on-screen keyboard, which the visual viewport leaves room
 * for. It shows only while the keyboard is open: closing the keyboard with the phone's own button
 * leaves the text area focused, and the toolbar would then cover the dialog's footer. It isn't
 * portaled out of the field: a modal dialog makes everything outside it inert, so taps on it would
 * reach whatever is behind it instead.
 */
function KeyboardToolbar({
  label,
  onCommand,
  onDone,
}: {
  label: string;
  onCommand: (command: MarkdownCommand) => void;
  onDone: () => void;
}) {
  const keyboard = useOnScreenKeyboard();
  if (!keyboard.open) {
    return null;
  }
  return (
    <div className={clsx(styles.docked)} style={{ bottom: keyboard.bottom }}>
      <MarkdownToolbar label={label} onCommand={onCommand} className={clsx(styles.dockedTools)}>
        <button
          type="button"
          className={clsx(styles.done)}
          onPointerDown={(event) => {
            event.preventDefault();
          }}
          onClick={onDone}
        >
          Done
        </button>
      </MarkdownToolbar>
    </div>
  );
}

/** Less than this is a browser's bar or rounding, not an on-screen keyboard (CSS pixels). */
const minKeyboardHeight = 100;

interface OnScreenKeyboard {
  open: boolean;
  /** How far above the layout viewport's bottom the visible area ends, which is where the keyboard starts. */
  bottom: number;
}

/**
 * Whether the on-screen keyboard is open, measured from the visual viewport. The page's viewport
 * meta tag asks every browser to shrink only the visual viewport for the keyboard
 * (`interactive-widget=resizes-visual`), so the layout viewport keeps its height. Multiplying by
 * the scale keeps pinch zoom from looking like a keyboard.
 */
function useOnScreenKeyboard(): OnScreenKeyboard {
  const [keyboard, setKeyboard] = useState<OnScreenKeyboard>({ open: false, bottom: 0 });
  useEffect(() => {
    const viewport = globalThis.visualViewport;
    if (viewport === null) {
      return;
    }
    const update = () => {
      const layoutHeight = globalThis.innerHeight;
      setKeyboard({
        open: layoutHeight - viewport.height * viewport.scale >= minKeyboardHeight,
        bottom: Math.max(0, layoutHeight - viewport.height - viewport.offsetTop),
      });
    };
    update();
    viewport.addEventListener('resize', update);
    viewport.addEventListener('scroll', update);
    return () => {
      viewport.removeEventListener('resize', update);
      viewport.removeEventListener('scroll', update);
    };
  }, []);
  return keyboard;
}
