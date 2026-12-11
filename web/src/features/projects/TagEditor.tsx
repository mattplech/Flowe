// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useState } from 'react';
import { limits } from '../../shared/api';
import {
  Alert,
  Button,
  ColorPicker,
  IconButton,
  PencilIcon,
  PlusIcon,
  Tag,
  TextField,
  TrashIcon,
  type AccentName,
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

/** Why a save failed: a message, about the name when it is the name's fault, and Reload for a conflict. */
export interface TagEditorError {
  message: string;
  isAboutName?: boolean;
  onReload?: () => void;
}

const nameLimits = limits.NewTag.name;

/**
 * A list of tags to create, rename, recolor and delete, as in the design's project settings
 * (requirements §7.1, §8.6): each tag a chip with Edit and Delete, which show while its row is
 * hovered or focused, and always on touch screens; editing turns the row into its name and color
 * with Cancel and Save, and the button below the list adds a tag the same way. It is no form of its
 * own, so it can sit inside one, such as the create-project dialog's: Enter in the name saves.
 *
 * Saving waits for `onSave`, which says why it failed, if it did.
 */
export function TagEditor({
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
  tags: readonly EditableTag[];
  /** The button that adds a tag, such as "New project tag". */
  addLabel: string;
  /** The most tags allowed, when the list knows it; otherwise the server refuses one too many. */
  maxTags?: number;
  /** Shown instead of the button once the list holds `maxTags`. */
  limitMessage?: string;
  /** The color a new tag starts with. */
  defaultColor: AccentName;
  /** Creates a tag, without `tag`, or changes one; resolves with why it failed, if it did. */
  onSave: (values: TagEditorValues, tag?: EditableTag) => Promise<TagEditorError | undefined>;
  onDelete: (tag: EditableTag) => void;
}) {
  // The tag being edited, or 'new' while one is added.
  const [editing, setEditing] = useState<string>();

  const editor = (tag?: EditableTag) => (
    <TagForm
      key={tag?.id ?? 'new'}
      tag={tag}
      defaultColor={defaultColor}
      onCancel={() => {
        setEditing(undefined);
      }}
      onSave={async (values) => {
        const error = await onSave(values, tag);
        if (error === undefined) {
          setEditing(undefined);
        }
        return error;
      }}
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
function TagForm({
  tag,
  defaultColor,
  onCancel,
  onSave,
}: {
  tag: EditableTag | undefined;
  defaultColor: AccentName;
  onCancel: () => void;
  onSave: (values: TagEditorValues) => Promise<TagEditorError | undefined>;
}) {
  const [values, setValues] = useState<TagEditorValues>({
    name: tag?.name ?? '',
    color: tag?.color ?? defaultColor,
  });
  const [error, setError] = useState<TagEditorError & { name: string }>();
  const [isSaving, setSaving] = useState(false);
  const name = values.name.trim();
  const unchanged = tag?.name === name && tag.color === values.color;

  const save = () => {
    if (name === '' || isSaving) {
      return;
    }
    if (unchanged) {
      onCancel();
      return;
    }
    setSaving(true);
    setError(undefined);
    void onSave({ name, color: values.color }).then((failure) => {
      setSaving(false);
      if (failure !== undefined) {
        setError({ ...failure, name: values.name });
      }
    });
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
      {error !== undefined && error.isAboutName !== true && (
        <Alert>
          {error.message}
          {error.onReload !== undefined && (
            <>
              {' '}
              <Button
                variant="quiet"
                onPress={() => {
                  // Someone else's change replaces the edit, which is dropped (requirements §9.1).
                  error.onReload?.();
                  onCancel();
                }}
              >
                Reload
              </Button>
            </>
          )}
        </Alert>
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
