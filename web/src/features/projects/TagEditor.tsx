// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useState } from 'react';
import { limits } from '../../shared/api';
import {
  Alert,
  Button,
  ColorPicker,
  ConflictNotice,
  IconButton,
  PencilIcon,
  PlusIcon,
  Tag,
  TextField,
  TrashIcon,
  type AccentName,
  type ConflictChange,
} from '../../shared/ui';
import styles from './TagEditor.module.css';

export interface EditableTag {
  id: string;
  name: string;
  color: AccentName;
}

export interface TagEditorValues {
  name: string;
  color: AccentName;
}

/**
 * Why a save failed: a message, about the name when it is the name's fault, or a conflict; for a
 * name of a tag in the trash, the offer to restore that tag instead (requirements §8.6).
 */
export interface TagEditorError {
  message: string;
  isAboutName?: boolean;
  /** Restores the tag in the trash that has the name; the form closes once it has. */
  restore?: { label: string; onRestore: () => Promise<TagEditorError | undefined> };
  /**
   * Someone else changed the tag since the user started editing it: their changes, and the choice
   * between Reload, which drops the edit, and Overwrite, which saves it over theirs (§9.1).
   */
  conflict?: {
    changes: readonly ConflictChange[];
    onReload: () => void;
    onOverwrite: () => Promise<TagEditorError | undefined>;
  };
}

const nameLimits = limits.NewTag.name;

/**
 * A list of tags to create, rename, recolor and delete, as in the design's project settings
 * (requirements §7.1, §8.6): each tag a chip with Edit and Delete, which show while its row is
 * hovered or focused, and always on touch screens; editing turns the row into its name and color
 * with Cancel and Save, and the button below the list adds a tag the same way. It is no form of its
 * own, so it can sit inside one, such as the create-project dialog's: Enter in the name saves.
 *
 * Saving waits for `onSave`, which gets the tag as it was when editing started, even if the list
 * has changed since, and says why it failed, if it did.
 */
export function TagEditor<T extends EditableTag>({
  label,
  tags,
  addLabel,
  maxTags,
  limitMessage,
  defaultColor,
  onSave,
  onDelete,
}: {
  /** What the list is, for screen readers, such as "Project tags". */
  label: string;
  tags: readonly T[];
  /** The button that adds a tag, such as "New project tag". */
  addLabel: string;
  /** The most tags allowed, when the list knows it; otherwise the server refuses one too many. */
  maxTags?: number;
  /** Shown instead of the button once the list holds `maxTags`. */
  limitMessage?: string;
  /** The color a new tag starts with. */
  defaultColor: AccentName;
  /** Creates a tag, without `tag`, or changes one; resolves with why it failed, if it did. */
  onSave: (values: TagEditorValues, tag?: T) => Promise<TagEditorError | undefined>;
  onDelete: (tag: T) => void;
}) {
  // The tag being edited, or 'new' while one is added.
  const [editing, setEditing] = useState<string>();

  const close = () => {
    setEditing(undefined);
  };
  const editor = (tag?: T) => (
    <TagForm
      key={tag?.id ?? 'new'}
      tag={tag}
      defaultColor={defaultColor}
      onCancel={close}
      onSave={onSave}
      onSaved={close}
    />
  );

  return (
    <div className={clsx(styles.editor)}>
      {tags.length > 0 && (
        <ul className={clsx(styles.list)} aria-label={label}>
          {tags.map((tag) =>
            editing === tag.id ? (
              <li key={tag.id}>{editor(tag)}</li>
            ) : (
              <li key={tag.id} className={clsx(styles.row)}>
                <span className={clsx(styles.chip)}>
                  <Tag name={tag.name} color={tag.color} />
                </span>
                <span className={clsx(styles.actions)}>
                  <IconButton
                    aria-label={`Edit ${tag.name}`}
                    className={clsx(styles.action)}
                    onPress={() => {
                      setEditing(tag.id);
                    }}
                  >
                    <PencilIcon size={16} />
                  </IconButton>
                  <IconButton
                    aria-label={`Delete ${tag.name}`}
                    className={clsx(styles.action)}
                    onPress={() => {
                      onDelete(tag);
                    }}
                  >
                    <TrashIcon size={16} />
                  </IconButton>
                </span>
              </li>
            ),
          )}
        </ul>
      )}
      {editing === 'new' ? (
        editor()
      ) : maxTags !== undefined && tags.length >= maxTags ? (
        <p className={clsx(styles.limit)}>{limitMessage}</p>
      ) : (
        <Button
          variant="quiet"
          className={clsx(styles.add)}
          onPress={() => {
            setEditing('new');
          }}
        >
          <PlusIcon size={16} aria-hidden />
          {addLabel}
        </Button>
      )}
    </div>
  );
}

/** The name and color of a tag being added or edited, with Cancel and Save. */
function TagForm<T extends EditableTag>({
  tag: shown,
  defaultColor,
  onCancel,
  onSave,
  onSaved,
}: {
  tag: T | undefined;
  defaultColor: AccentName;
  onCancel: () => void;
  onSave: (values: TagEditorValues, tag?: T) => Promise<TagEditorError | undefined>;
  onSaved: () => void;
}) {
  // The tag as it was when editing started, whose version the edit is saved with (§9.1).
  const [tag] = useState(shown);
  const [values, setValues] = useState<TagEditorValues>({
    name: tag?.name ?? '',
    color: tag?.color ?? defaultColor,
  });
  const [error, setError] = useState<TagEditorError & { name: string }>();
  const [isSaving, setSaving] = useState(false);
  const name = values.name.trim();
  const unchanged = tag?.name === name && tag.color === values.color;

  /** Waits for a save: the form closes when it went through, and says why when it didn't. */
  const settle = (saving: Promise<TagEditorError | undefined>) => {
    setSaving(true);
    setError(undefined);
    void saving.then((failure) => {
      setSaving(false);
      if (failure === undefined) {
        onSaved();
      } else {
        setError({ ...failure, name: values.name });
      }
    });
  };

  const save = () => {
    if (name === '' || isSaving) {
      return;
    }
    if (unchanged) {
      onCancel();
      return;
    }
    settle(onSave({ name, color: values.color }, tag));
  };

  return (
    <div
      role="group"
      aria-label={tag === undefined ? 'New tag' : `Edit ${tag.name}`}
      className={clsx(styles.form)}
    >
      <TextField
        label="Name"
        compact
        value={values.name}
        maxLength={nameLimits.maxLength}
        isRequired
        validationBehavior="aria"
        validate={(value) =>
          error?.isAboutName === true && value === error.name ? error.message : null
        }
        onChange={(value) => {
          setValues({ ...values, name: value });
        }}
        onKeyDown={(event) => {
          if (event.key === 'Enter') {
            // Inside another form, Enter would submit that one instead.
            event.preventDefault();
            save();
          } else if (event.key === 'Escape') {
            event.preventDefault();
            onCancel();
          } else {
            event.continuePropagation();
          }
        }}
      />
      <ColorPicker
        label="Color"
        value={values.color}
        onChange={(color) => {
          setValues({ ...values, color });
        }}
      />
      {error?.conflict !== undefined ? (
        <ConflictNotice
          subject="this tag"
          changes={error.conflict.changes}
          isPending={isSaving}
          onReload={() => {
            // Someone else's change replaces the edit, which is dropped (requirements §9.1).
            error.conflict?.onReload();
            onCancel();
          }}
          onOverwrite={() => {
            if (error.conflict !== undefined) {
              settle(error.conflict.onOverwrite());
            }
          }}
        />
      ) : (
        error !== undefined &&
        error.isAboutName !== true && (
          <Alert>
            {error.message}
            {error.restore !== undefined && (
              <Button
                variant="secondary"
                isDisabled={isSaving}
                onPress={() => {
                  if (error.restore !== undefined) {
                    settle(error.restore.onRestore());
                  }
                }}
              >
                {error.restore.label}
              </Button>
            )}
          </Alert>
        )
      )}
      <div className={clsx(styles.buttons)}>
        <Button variant="secondary" onPress={onCancel}>
          Cancel
        </Button>
        <Button isDisabled={name === '' || isSaving} onPress={save}>
          {tag === undefined ? 'Add' : 'Save'}
        </Button>
      </div>
    </div>
  );
}
