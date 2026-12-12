// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useEffect, useState } from 'react';
import {
  Button as AriaButton,
  Dialog as AriaDialog,
  DialogTrigger,
  ListBox,
  ListBoxItem,
  Popover,
} from 'react-aria-components';
import { limits } from '../../shared/api';
import {
  accentClass,
  accentNames,
  Button,
  CheckIcon,
  CloseIcon,
  Dialog,
  IconButton,
  phoneQuery,
  PlusIcon,
  SearchField,
  Tag,
  TagList,
  TrashIcon,
  useMediaQuery,
  VisuallyHidden,
  type AccentName,
} from '../../shared/ui';
import type { TaskTag } from './api';
import listStyles from './Assignees.module.css';
import styles from './Tags.module.css';

/** The most tags a task can have, trash included (architecture: Limits). */
export const maxTaskTags = limits.NewTask.tags.maxItems;

const nameLimits = limits.NewTag.name;

/** A tag in the trash, which the picker offers to restore rather than create one with its name (requirements §8.6). */
export type TagInTrash = Pick<TaskTag, 'id' | 'name' | 'color'>;

export interface TagsFieldProps {
  /** The task's tags, those whose removal waits for its "Undo" popup already left out. */
  tags: readonly TaskTag[];
  /** The project's tags, which the picker offers (requirements §8.6). */
  projectTags: readonly TaskTag[];
  /** UpdateTask: the remove buttons and the picker are shown only with it. */
  canEdit: boolean;
  /** ManageTags: the picker also creates tags. */
  canCreate: boolean;
  onAdd: (tagId: string) => void;
  onRemove: (tagId: string) => void;
  /** Creates a tag and adds it to the task; true when both succeeded. */
  onCreate: (name: string, color: AccentName) => Promise<boolean>;
  /** With ManageTags: the project's tags in the trash, as far as they are known. */
  tagsInTrash?: readonly TagInTrash[] | undefined;
  /** Restores a tag from the trash and adds it to the task; true when both succeeded. */
  onRestore?: ((tagId: string) => Promise<boolean>) | undefined;
  /**
   * Asks for the tags in the trash, the first time a search names no tag: only then may one of
   * them be offered, so the trash isn't loaded for every dialog.
   */
  onNeedTagsInTrash?: (() => void) | undefined;
}

/**
 * A task's tags (requirements §8.3, §8.6): chips, each with its remove button, shown while the
 * chip is hovered or focused and always on touch screens, and an "Add tag" button after them that
 * opens a picker of the project's tags, with a search field. The picker toggles: choosing a tag
 * the task has removes it. With ManageTags, a search that names no tag offers "Create tag" with a
 * choice of colors, or, when a tag in the trash has the name, to restore that tag. On phones the tags are one line, whose chips that don't fit collapse into
 * "+N"; it opens a sheet with the list and "Add tag", and the picker is a sheet too.
 */
export function TagsField(props: TagsFieldProps) {
  const isPhone = useMediaQuery(phoneQuery);
  // Without tags and without the picker, there is nothing to show.
  if (!props.canEdit && props.tags.length === 0) {
    return null;
  }
  return isPhone ? <PhoneTags {...props} /> : <DesktopTags {...props} />;
}

function DesktopTags(props: TagsFieldProps) {
  const { tags, canEdit, onRemove } = props;
  return (
    <section className={clsx(listStyles.field)} aria-labelledby="task-tags">
      <h3 id="task-tags" className={clsx(listStyles.headingText)}>
        Tags
      </h3>
      <div className={clsx(styles.chips)}>
        <TagChips tags={tags} canEdit={canEdit} onRemove={onRemove} />
        {canEdit && (
          <DialogTrigger>
            <IconButton aria-label="Add tag" className={clsx(styles.add)}>
              <PlusIcon size={16} />
            </IconButton>
            <Popover className={clsx(listStyles.popover)} placement="bottom start">
              <AriaDialog className={clsx(listStyles.pickerDialog)} aria-label="Add tags">
                <TagPicker {...props} />
              </AriaDialog>
            </Popover>
          </DialogTrigger>
        )}
      </div>
    </section>
  );
}

function PhoneTags(props: TagsFieldProps) {
  const { tags, canEdit, onRemove } = props;
  const [isListOpen, setListOpen] = useState(false);
  const [isPickerOpen, setPickerOpen] = useState(false);
  const names = tags.map((tag) => tag.name).join(', ');
  return (
    <div className={clsx(listStyles.phoneRow)}>
      <span className={clsx(listStyles.phoneLabel)}>Tags</span>
      {tags.length === 0 ? (
        <AriaButton
          className={clsx(listStyles.assign, listStyles.phoneAssign)}
          onPress={() => {
            setPickerOpen(true);
          }}
        >
          <PlusIcon size={16} aria-hidden />
          Add tag
        </AriaButton>
      ) : (
        // Named by its text rather than aria-label, which would leave out what it shows.
        <AriaButton
          className={clsx(listStyles.line, styles.phoneLine)}
          onPress={() => {
            setListOpen(true);
          }}
        >
          <VisuallyHidden>{`Tags: ${names}`}</VisuallyHidden>
          <span className={clsx(styles.phoneTags)} aria-hidden="true">
            <TagList tags={tags} />
          </span>
        </AriaButton>
      )}
      <Dialog
        title="Tags"
        isOpen={isListOpen && !isPickerOpen}
        onClose={() => {
          setListOpen(false);
        }}
        footer={
          canEdit ? (
            <Button
              className={clsx(listStyles.wide)}
              onPress={() => {
                setPickerOpen(true);
              }}
            >
              <PlusIcon size={16} aria-hidden />
              Add tag
            </Button>
          ) : undefined
        }
      >
        {tags.length === 0 ? (
          <p className={clsx(listStyles.none)}>This task has no tags.</p>
        ) : (
          <div className={clsx(styles.chips)}>
            <TagChips tags={tags} canEdit={canEdit} onRemove={onRemove} />
          </div>
        )}
      </Dialog>
      <Dialog
        title="Add tags"
        isOpen={isPickerOpen}
        onClose={() => {
          setPickerOpen(false);
        }}
      >
        <TagPicker {...props} />
      </Dialog>
    </div>
  );
}

/** The task's tags as chips, each with its remove button; the list scrolls once it is long (requirements §8.3). */
function TagChips({
  tags,
  canEdit,
  onRemove,
}: {
  tags: readonly TaskTag[];
  canEdit: boolean;
  onRemove: (tagId: string) => void;
}) {
  if (tags.length === 0) {
    return null;
  }
  return (
    <ul className={clsx(styles.list)} aria-label="Tags">
      {tags.map((tag) => (
        <li key={tag.id} className={clsx(styles.chip, accentClass(tag.color))}>
          <bdi className={clsx(styles.chipName)}>{tag.name}</bdi>
          {canEdit && (
            <AriaButton
              aria-label={`Remove the tag ${tag.name}`}
              className={clsx(styles.remove)}
              onPress={() => {
                onRemove(tag.id);
              }}
            >
              <CloseIcon size={12} aria-hidden />
            </AriaButton>
          )}
        </li>
      ))}
    </ul>
  );
}

/**
 * The project's tags by name, with a search field. Those the task has are marked, and choosing one
 * of them removes it (requirements §8.3). A task with the most tags allowed offers no more. With
 * ManageTags, a search that names no tag offers to create it in a color of the palette (§8.6).
 */
function TagPicker({
  tags,
  projectTags,
  canCreate,
  onAdd,
  onRemove,
  onCreate,
  tagsInTrash = [],
  onRestore,
  onNeedTagsInTrash,
}: TagsFieldProps) {
  const [text, setText] = useState('');
  const [isCreating, setCreating] = useState(false);
  const name = text.trim();
  const needle = name.toLocaleLowerCase();
  const added = new Set(tags.map((tag) => tag.id));
  const isFull = tags.length >= maxTaskTags;
  const shown = projectTags
    .filter((tag) => needle === '' || tag.name.toLocaleLowerCase().includes(needle))
    .toSorted((left, right) =>
      left.name.localeCompare(right.name, undefined, { sensitivity: 'base', numeric: true }),
    );
  const exists = projectTags.some((tag) => tag.name.toLocaleLowerCase() === needle);
  // Counted in code points, as the server counts (architecture: Limits).
  const tooLong = Array.from(name).length > nameLimits.maxLength;
  const namesUnknownTag = canCreate && onRestore !== undefined && name !== '' && !exists;
  useEffect(() => {
    if (namesUnknownTag) {
      onNeedTagsInTrash?.();
    }
  }, [namesUnknownTag, onNeedTagsInTrash]);
  const inTrash =
    canCreate && onRestore !== undefined && name !== '' && !exists
      ? tagsInTrash.find((tag) => tag.name.toLocaleLowerCase() === needle)
      : undefined;
  const offersCreate = canCreate && name !== '' && !exists && !isFull && inTrash === undefined;

  const restore = (tag: TagInTrash) => {
    setCreating(true);
    void onRestore?.(tag.id).then((restored) => {
      setCreating(false);
      if (restored) {
        setText('');
      }
    });
  };

  const create = (color: AccentName) => {
    setCreating(true);
    void onCreate(name, color).then((created) => {
      setCreating(false);
      if (created) {
        setText('');
      }
    });
  };

  return (
    <div className={clsx(listStyles.picker)}>
      <SearchField
        aria-label="Search tags"
        placeholder="Search tags…"
        value={text}
        onChange={setText}
      />
      {shown.length > 0 && (
        <ListBox
          aria-label="Tags of the project"
          selectionMode="multiple"
          // Escape closes the picker; by default it would clear the selection, removing every tag.
          escapeKeyBehavior="none"
          selectedKeys={[...added]}
          disabledKeys={
            isFull ? shown.filter((tag) => !added.has(tag.id)).map((tag) => tag.id) : []
          }
          items={shown}
          className={clsx(listStyles.options)}
          onSelectionChange={(keys) => {
            const selected = new Set(
              keys === 'all' ? shown.map((tag) => tag.id) : [...keys].map(String),
            );
            for (const tag of shown) {
              if (selected.has(tag.id) && !added.has(tag.id)) {
                onAdd(tag.id);
              } else if (!selected.has(tag.id) && added.has(tag.id)) {
                onRemove(tag.id);
              }
            }
          }}
        >
          {(tag: TaskTag) => (
            <ListBoxItem
              id={tag.id}
              textValue={tag.name}
              className={clsx(listStyles.option, styles.option)}
            >
              {({ isSelected }) => (
                <>
                  <span className={clsx(styles.optionTag)}>
                    <Tag name={tag.name} color={tag.color} />
                  </span>
                  {isSelected && <CheckIcon size={16} className={listStyles.check} aria-hidden />}
                </>
              )}
            </ListBoxItem>
          )}
        </ListBox>
      )}
      {inTrash !== undefined && !isFull && (
        <div
          className={clsx(styles.create)}
          role="group"
          aria-label={`“${inTrash.name}” is in the trash`}
        >
          <span className={clsx(styles.createLabel)}>
            <TrashIcon size={16} aria-hidden />
            <span>
              “<bdi>{inTrash.name}</bdi>” is in the trash
            </span>
          </span>
          <Button
            variant="secondary"
            isDisabled={isCreating}
            onPress={() => {
              restore(inTrash);
            }}
          >
            Restore tag
          </Button>
        </div>
      )}
      {offersCreate &&
        (tooLong ? (
          <p className={clsx(listStyles.none)}>
            {`Tag names have at most ${String(nameLimits.maxLength)} characters.`}
          </p>
        ) : (
          <div className={clsx(styles.create)} role="group" aria-label={`Create tag “${name}”`}>
            <span className={clsx(styles.createLabel)}>
              <PlusIcon size={16} aria-hidden />
              <span>
                Create tag “<bdi>{name}</bdi>”
              </span>
            </span>
            <div className={clsx(styles.swatches)}>
              {accentNames.map((color) => (
                <AriaButton
                  key={color}
                  aria-label={`Create “${name}” in ${colorName(color)}`}
                  isDisabled={isCreating}
                  className={clsx(styles.swatch, accentClass(color))}
                  onPress={() => {
                    create(color);
                  }}
                />
              ))}
            </div>
          </div>
        ))}
      <p className={clsx(styles.status)} aria-live="polite">
        {shown.length === 0 && name !== ''
          ? `No tag named “${name}”`
          : projectTags.length === 0
            ? canCreate
              ? 'This project has no tags yet. Type a name to create one.'
              : 'This project has no tags yet.'
            : `${String(tags.length)} of ${String(maxTaskTags)} tags on this task`}
      </p>
    </div>
  );
}

function colorName(color: AccentName): string {
  return color.charAt(0).toUpperCase() + color.slice(1);
}
