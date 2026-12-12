// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useEffect, useState } from 'react';
import { ApiError, fieldErrorsOf, formErrorOf, limits } from '../../shared/api';
import {
  AlertIcon,
  accentClass,
  Button,
  ColorPicker,
  Dialog,
  DialogButtons,
  DialogStatus,
  Form,
  MarkdownEditor,
  ProjectIcon,
  TextField,
  type AccentName,
} from '../../shared/ui';
import { useCreateProject, useProjectKeyCheck, type ApiProjectSummary } from './api';
import styles from './CreateProjectDialog.module.css';
import { ProjectKeyField, type KeyStatus } from './ProjectKeyField';
import { TagEditor, type EditableTag } from './TagEditor';

/** The most project tags a project can have (architecture: Limits). */
const maxProjectTags = limits.CreateProject.tags.maxItems;

/** How long typing must pause before a key is checked, so checks stay well within their limit. */
const checkDelay = 400;

const formId = 'create-project';

/**
 * "New project" (requirements §7.1): name, project key, description, color and project tags, which
 * are saved with the project. Project icons join the dialog with the step that brings them. The key
 * is generated from the name until the user types one; a generated key is always free when shown.
 */
export function CreateProjectDialog({
  isOpen,
  onClose,
  onCreated,
}: {
  isOpen: boolean;
  onClose: () => void;
  onCreated: (project: ApiProjectSummary) => void;
}) {
  const createProject = useCreateProject();
  const close = () => {
    createProject.reset();
    onClose();
  };

  return (
    <Dialog
      title="New project"
      isOpen={isOpen}
      onClose={close}
      sheetAction={
        <Button type="submit" form={formId} isDisabled={createProject.isPending}>
          Create
        </Button>
      }
      sheetNotice={<FormError error={createProject.error} className={clsx(styles.phoneError)} />}
      footer={
        <>
          <DialogStatus>
            <FormError error={createProject.error} />
          </DialogStatus>
          <DialogButtons>
            <Button variant="secondary" onPress={close}>
              Cancel
            </Button>
            <Button type="submit" form={formId} isDisabled={createProject.isPending}>
              Create project
            </Button>
          </DialogButtons>
        </>
      }
    >
      <CreateProjectForm
        error={createProject.error}
        onSubmit={(request) => {
          createProject.mutate(request, {
            onSuccess: (project) => {
              createProject.reset();
              onCreated(project);
            },
          });
        }}
      />
    </Dialog>
  );
}

function CreateProjectForm({
  error,
  onSubmit,
}: {
  error: Error | null;
  onSubmit: (request: Parameters<ReturnType<typeof useCreateProject>['mutate']>[0]) => void;
}) {
  const [name, setName] = useState('');
  const [typedKey, setTypedKey] = useState('');
  const [description, setDescription] = useState('');
  const [color, setColor] = useState<AccentName>('blue');
  const [tags, setTags] = useState<readonly EditableTag[]>([]);
  const [tagSequence, setTagSequence] = useState(0);
  const keyTyped = typedKey !== '';

  const pausedName = useDebouncedValue(name.trim(), checkDelay);
  const pausedKey = useDebouncedValue(typedKey, checkDelay);
  const keyValid = isValidKey(typedKey);
  const check = useProjectKeyCheck(
    keyTyped
      ? keyValid && pausedKey === typedKey
        ? { key: typedKey }
        : undefined
      : pausedName === ''
        ? undefined
        : { name: pausedName },
  );
  const generatedKey = !keyTyped && name.trim() !== '' ? (check.data?.key ?? '') : '';
  const key = keyTyped ? typedKey : generatedKey;

  return (
    <Form
      id={formId}
      fieldErrors={fieldErrorsOfCreation(error)}
      onSubmit={() => {
        onSubmit({
          name,
          key: keyTyped ? typedKey : null,
          description: description.trim() === '' ? null : description,
          color,
          tags: tags.map((tag) => ({ name: tag.name, color: tag.color })),
        });
      }}
      className={clsx(styles.form)}
    >
      <TextField
        name="name"
        label="Name"
        compact
        value={name}
        onChange={setName}
        maxLength={limits.CreateProject.name.maxLength}
        isRequired
      />
      <ProjectKeyField
        value={key}
        onChange={setTypedKey}
        status={keyStatus({
          keyTyped,
          keyValid,
          hasKey: key !== '',
          isChecking:
            check.isFetching || (keyTyped ? pausedKey !== typedKey : pausedName !== name.trim()),
          isError: check.isError,
          available: check.data?.available,
        })}
      />
      <MarkdownEditor
        label="Description"
        name="description"
        value={description}
        onChange={setDescription}
        placeholder="What is this project about?"
        maxLength={limits.CreateProject.description.maxLength}
      />
      <ColorPicker
        label="Color"
        value={color}
        onChange={setColor}
        preview={
          <span className={clsx(styles.preview, accentClass(color))} aria-hidden>
            <ProjectIcon size={24} />
          </span>
        }
      />
      <div role="group" aria-labelledby="new-project-tags" className={clsx(styles.tags)}>
        <span id="new-project-tags" className={clsx(styles.tagsLabel)}>
          Project tags
        </span>
        <TagEditor
          label="Project tags"
          tags={tags}
          addLabel="New project tag"
          maxTags={maxProjectTags}
          limitMessage={`A project can have at most ${String(maxProjectTags)} project tags.`}
          defaultColor={color}
          onSave={(values, tag) => {
            // Names are unique within the project regardless of letter case (requirements §7.1).
            const taken = tags.some(
              (other) =>
                other.id !== tag?.id &&
                other.name.toLocaleLowerCase() === values.name.toLocaleLowerCase(),
            );
            if (taken) {
              return Promise.resolve({
                message: 'Another project tag already has this name.',
                isAboutName: true,
              });
            }
            if (tag === undefined) {
              setTags([...tags, { id: `new-${String(tagSequence)}`, ...values }]);
              setTagSequence(tagSequence + 1);
            } else {
              setTags(tags.map((other) => (other.id === tag.id ? { ...other, ...values } : other)));
            }
            return Promise.resolve(undefined);
          }}
          onDelete={(tag) => {
            setTags(tags.filter((other) => other.id !== tag.id));
          }}
        />
      </div>
    </Form>
  );
}

function keyStatus(state: {
  keyTyped: boolean;
  keyValid: boolean;
  hasKey: boolean;
  isChecking: boolean;
  isError: boolean;
  available: boolean | undefined;
}): KeyStatus {
  if (state.keyTyped && !state.keyValid) {
    return 'invalid';
  }
  if (!state.hasKey && !state.keyTyped) {
    return state.isChecking ? 'checking' : 'none';
  }
  if (state.isChecking) {
    return 'checking';
  }
  if (state.isError) {
    return 'unknown';
  }
  return state.available === false ? 'unavailable' : 'available';
}

/** The rule of the server (requirements §7.1), so a key that can't be valid isn't sent to be checked. */
function isValidKey(key: string): boolean {
  return /^[A-Z0-9]{2,7}$/.test(key) && /[A-Z]/.test(key);
}

/** A key taken in the meantime belongs to the key field, like the field's own rules. */
function fieldErrorsOfCreation(error: Error | null): Record<string, string[]> {
  return error instanceof ApiError && error.code === 'project.key_unavailable'
    ? { key: [error.message] }
    : fieldErrorsOf(error);
}

function FormError({ error, className }: { error: Error | null; className?: string }) {
  const message =
    error instanceof ApiError && error.code === 'project.key_unavailable'
      ? undefined
      : formErrorOf(error);
  if (message === undefined) {
    return null;
  }
  return (
    <p className={clsx(styles.error, className)} role="alert">
      <AlertIcon size={16} className={clsx(styles.errorIcon)} />
      {message}
    </p>
  );
}

function useDebouncedValue<T>(value: T, delay: number): T {
  const [paused, setPaused] = useState(value);
  useEffect(() => {
    const timer = setTimeout(() => {
      setPaused(value);
    }, delay);
    return () => {
      clearTimeout(timer);
    };
  }, [value, delay]);
  return paused;
}
