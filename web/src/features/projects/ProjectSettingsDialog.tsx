// SPDX-License-Identifier: AGPL-3.0-or-later

import { useQuery, useQueryClient } from '@tanstack/react-query';
import clsx from 'clsx';
import { useState, type Key } from 'react';
import { Tab, TabList, TabPanel, Tabs } from 'react-aria-components';
import {
  ApiError,
  conflictOf,
  fieldErrorsOf,
  formErrorOf,
  itemInTrashOf,
  limits,
} from '../../shared/api';
import { offerUndo, scheduleRemoval, usePendingItems } from '../../shared/lib';
import {
  accentClass,
  Alert,
  AlertIcon,
  Button,
  ColorPicker,
  ConflictColor,
  ConflictNotice,
  Dialog,
  DialogButtons,
  DialogStatus,
  Form,
  MarkdownEditor,
  MarkdownPreview,
  phoneQuery,
  ProjectIcon,
  SettingsIcon,
  TagIcon,
  TagsIcon,
  TextField,
  useMediaQuery,
  type AccentName,
  type ConflictChange,
} from '../../shared/ui';
import { projectDetailsQuery, useUpdateProject, type ProjectDetails } from './api';
import { DeleteProjectDialog } from './DeleteProjectDialog';
import { ProjectBadge } from './ProjectBadge';
import styles from './ProjectSettingsDialog.module.css';
import {
  TagEditor,
  type EditableTag,
  type TagEditorError,
  type TagEditorValues,
} from './TagEditor';
import { deleteProjectTag, tagsQuery, useProjectTagChanges, useTaskTagChanges } from './tagsApi';
import { TransferOwnershipDialog } from './TransferOwnershipDialog';

const formId = 'project-settings';

type Section = 'general' | 'projectTags' | 'taskTags' | 'danger';

const sectionIds: readonly Section[] = ['general', 'projectTags', 'taskTags', 'danger'];

export interface ProjectSettingsDialogProps {
  /** The project, with what is known of it before its details load. */
  project: { key: string; name: string; color: AccentName };
  /** The signed-in user, who can't transfer the ownership to themselves. */
  currentUserId: string;
  onClose: () => void;
  /**
   * After General was saved, with the project as it is now. The caller closes the settings and
   * opens Project details, which show the result (requirements §7.1).
   */
  onSaved: (project: ProjectDetails) => void;
  /** After the ownership went to another member: the user, now an Admin, can't open the settings. */
  onOwnershipTransferred: () => void;
  /** After the project was deleted. */
  onDeleted: () => void;
  /** After a tag of the project's tasks was created, changed or deleted, for the board's tags. */
  onTaskTagsChanged?: (() => void) | undefined;
}

/**
 * The project settings (requirements §7.1). With ManageProject: General, with the name, description
 * and color, the key shown but locked; Project tags; and the Danger zone, with ownership transfer
 * and deletion. With ManageTags: Task tags, the only section of users with ManageTags alone, such
 * as Members. Desktops list the sections on the left; phones show them as tabs above. Saving
 * General closes the settings and returns to Project details; the tag sections save each tag at once.
 *
 * While General has unsaved changes, Esc and a click beside the dialog don't close it, so a slip
 * can't lose them; the close button and Cancel do. General and the tags are saved with the version
 * they had when the user started changing them: when someone else changed them since, a notice
 * lists their changes and offers Reload or Overwrite (requirements §9.1).
 */
export function ProjectSettingsDialog({
  project,
  currentUserId,
  onClose,
  onSaved,
  onOwnershipTransferred,
  onDeleted,
  onTaskTagsChanged,
}: ProjectSettingsDialogProps) {
  const details = useQuery(projectDetailsQuery(project.key));
  const isPhone = useMediaQuery(phoneQuery);
  const [chosen, setSection] = useState<Section>();
  const permissions = details.data?.permissions ?? [];
  const canManageProject = permissions.includes('manageProject');
  const sections = sectionIds.filter((id) =>
    id === 'taskTags' ? permissions.includes('manageTags') : canManageProject,
  );
  const section = chosen !== undefined && sections.includes(chosen) ? chosen : sections[0];
  // General's values once the user changed them, with the project as it was then: the details may
  // be loaded again meanwhile, but the edit stays one of what the user saw (requirements §9.1).
  const [form, setForm] = useState<{ values: GeneralForm; opened: ProjectDetails }>();
  const [confirming, setConfirming] = useState<'transfer' | 'delete'>();
  const update = useUpdateProject(project.key);
  const shown = details.data ?? project;

  const opened = form?.opened ?? details.data;
  const base = opened === undefined ? undefined : formOf(opened);
  const current = form?.values ?? base;
  const isDirty = base !== undefined && current !== undefined && !sameForm(base, current);
  const conflict = conflictOf(update.error) as ProjectDetails | undefined;

  /** Sends the fields the user changed; Overwrite sends them with the project's version now. */
  const save = (version = opened?.version) => {
    if (version === undefined || current === undefined || base === undefined) {
      return;
    }
    update.mutate(
      {
        version,
        ...(current.name !== base.name ? { name: current.name } : {}),
        ...(current.description !== base.description ? { description: current.description } : {}),
        ...(current.color !== base.color ? { color: current.color } : {}),
      },
      {
        onSuccess: (saved) => {
          setForm(undefined);
          onSaved(saved);
        },
      },
    );
  };

  const reload = () => {
    // Someone else's change replaces the form; the user's edits are dropped (requirements §9.1).
    update.reset();
    setForm(undefined);
    void details.refetch();
  };

  const close = () => {
    update.reset();
    onClose();
  };

  return (
    <>
      <Dialog
        title="Project settings"
        subtitle={
          <>
            <bdi>{shown.name}</bdi> · {shown.key}
          </>
        }
        leading={<ProjectBadge color={shown.color} />}
        isOpen
        onClose={close}
        isKeyboardDismissDisabled={isDirty}
        className={clsx(styles.dialog)}
        footer={
          section === 'general' && current !== undefined ? (
            <>
              <DialogStatus>
                <SaveStatus error={update.error} isDirty={isDirty} />
              </DialogStatus>
              <DialogButtons>
                {!isPhone && (
                  <Button variant="secondary" onPress={close}>
                    Cancel
                  </Button>
                )}
                <Button
                  type="submit"
                  form={formId}
                  isDisabled={!isDirty || update.isPending || current.name.trim() === ''}
                >
                  Save changes
                </Button>
              </DialogButtons>
            </>
          ) : undefined
        }
      >
        {details.data === undefined || current === undefined ? (
          <p className={clsx(styles.message)} role={details.isError ? 'alert' : undefined}>
            {details.isError
              ? 'The project settings couldn’t be loaded. Try again later.'
              : 'Loading…'}
          </p>
        ) : (
          <Tabs
            orientation={isPhone ? 'horizontal' : 'vertical'}
            selectedKey={section ?? 'general'}
            onSelectionChange={(key: Key) => {
              setSection(sectionIds.find((id) => id === key));
            }}
            className={clsx(styles.layout)}
          >
            <TabList aria-label="Sections" className={clsx(styles.sections)}>
              {canManageProject && (
                <Tab id="general" className={clsx(styles.section)}>
                  <SettingsIcon size={16} aria-hidden className={clsx(styles.sectionIcon)} />
                  General
                </Tab>
              )}
              {canManageProject && (
                <Tab id="projectTags" className={clsx(styles.section)}>
                  <TagIcon size={16} aria-hidden className={clsx(styles.sectionIcon)} />
                  Project tags
                </Tab>
              )}
              {sections.includes('taskTags') && (
                <Tab id="taskTags" className={clsx(styles.section)}>
                  <TagsIcon size={16} aria-hidden className={clsx(styles.sectionIcon)} />
                  Task tags
                </Tab>
              )}
              {canManageProject && (
                <Tab id="danger" className={clsx(styles.section, styles.dangerSection)}>
                  <AlertIcon size={16} aria-hidden className={clsx(styles.sectionIcon)} />
                  Danger zone
                </Tab>
              )}
            </TabList>
            <TabPanel id="general" className={clsx(styles.panel)}>
              <h3 className={clsx(styles.heading)}>General</h3>
              {conflict !== undefined && opened !== undefined && (
                <ConflictNotice
                  subject="these settings"
                  changes={projectConflictChanges(opened, conflict)}
                  isPending={update.isPending}
                  onReload={reload}
                  onOverwrite={() => {
                    save(conflict.version);
                  }}
                />
              )}
              <GeneralSection
                projectKey={details.data.key}
                value={current}
                error={update.error}
                onChange={(values) => {
                  setForm({ values, opened: form?.opened ?? details.data });
                }}
                onSubmit={() => {
                  save();
                }}
              />
            </TabPanel>
            <TabPanel id="projectTags" className={clsx(styles.panel)}>
              <h3 className={clsx(styles.heading)}>Project tags</h3>
              <p className={clsx(styles.sectionDescription)}>
                Shown on the project’s card on the home page.
              </p>
              <ProjectTagsSection project={details.data} onReload={() => details.refetch()} />
            </TabPanel>
            <TabPanel id="taskTags" className={clsx(styles.panel)}>
              <h3 className={clsx(styles.heading)}>Task tags</h3>
              <p className={clsx(styles.sectionDescription)}>
                Added to tasks and used in the board’s filters.
              </p>
              <TaskTagsSection projectKey={details.data.key} onChanged={onTaskTagsChanged} />
            </TabPanel>
            <TabPanel id="danger" className={clsx(styles.panel)}>
              <h3 className={clsx(styles.heading, styles.dangerHeading)}>Danger zone</h3>
              <div className={clsx(styles.dangerCard)}>
                <div className={clsx(styles.dangerRow)}>
                  <div className={clsx(styles.dangerText)}>
                    <p className={clsx(styles.dangerTitle)}>Transfer ownership</p>
                    <p className={clsx(styles.dangerDescription)}>
                      Make another member the Owner. You become an Admin.
                    </p>
                  </div>
                  <Button
                    variant="secondary"
                    onPress={() => {
                      setConfirming('transfer');
                    }}
                  >
                    Transfer ownership
                  </Button>
                </div>
                <div className={clsx(styles.dangerRow)}>
                  <div className={clsx(styles.dangerText)}>
                    <p className={clsx(styles.dangerTitle)}>Delete project</p>
                    <p className={clsx(styles.dangerDescription)}>
                      Deletes all its tasks, files and activity log. This can’t be undone.
                    </p>
                  </div>
                  <Button
                    variant="danger"
                    onPress={() => {
                      setConfirming('delete');
                    }}
                  >
                    Delete project
                  </Button>
                </div>
              </div>
            </TabPanel>
          </Tabs>
        )}
      </Dialog>
      {confirming === 'transfer' && details.data !== undefined && (
        <TransferOwnershipDialog
          project={details.data}
          currentUserId={currentUserId}
          onClose={() => {
            setConfirming(undefined);
          }}
          onTransferred={onOwnershipTransferred}
        />
      )}
      {confirming === 'delete' && details.data !== undefined && (
        <DeleteProjectDialog
          project={details.data}
          onClose={() => {
            setConfirming(undefined);
          }}
          onDeleted={onDeleted}
        />
      )}
    </>
  );
}

/** The most project tags a project can have (architecture: Limits). */
const maxProjectTags = limits.CreateProject.tags.maxItems;

/**
 * The project's own tags (requirements §7.1), each saved at once. Deleting one hides it at once
 * with an "Undo" popup, and is sent, for good, when the popup runs out.
 */
function ProjectTagsSection({
  project,
  onReload,
}: {
  project: ProjectDetails;
  onReload: () => Promise<unknown>;
}) {
  const queryClient = useQueryClient();
  const changes = useProjectTagChanges(project.key);
  const pending = usePendingItems(project.id);
  return (
    <TagEditor
      label="Project tags"
      tags={project.tags.filter((tag) => !pending.has(tag.id))}
      addLabel="New project tag"
      maxTags={maxProjectTags}
      limitMessage={`A project can have at most ${String(maxProjectTags)} project tags.`}
      defaultColor="blue"
      onSave={async (values, tag) => {
        if (tag !== undefined) {
          return changeTag(
            tag,
            values,
            tag.version,
            (changed) => changes.update.mutateAsync({ id: tag.id, changes: changed }),
            'project_tag.name_taken',
            () => void onReload(),
          );
        }
        try {
          await changes.create.mutateAsync(values);
          return undefined;
        } catch (error) {
          return tagErrorOf(error, 'project_tag.name_taken');
        }
      }}
      onDelete={(tag) => {
        scheduleRemoval({
          message: `Deleted the project tag “${tag.name}”`,
          scope: project.id,
          item: tag.id,
          send: ({ keepalive }) => deleteProjectTag(queryClient, project.key, tag.id, keepalive),
        });
      }}
    />
  );
}

/**
 * The tags of the project's tasks (requirements §8.6), each saved at once. Deleting one moves it
 * to the trash, with an "Undo" popup (§8.8, §8.11); a rename to the name of a tag in the trash is
 * refused with the offer to restore that tag.
 */
function TaskTagsSection({
  projectKey,
  onChanged,
}: {
  projectKey: string;
  onChanged: (() => void) | undefined;
}) {
  const tags = useQuery(tagsQuery(projectKey));
  const changes = useTaskTagChanges(projectKey);
  const [failure, setFailure] = useState<string>();

  /** Restores a tag from the trash, as "Undo" and the offer for a name in the trash do. */
  const restore = async (tagId: string): Promise<TagEditorError | undefined> => {
    try {
      await changes.restore.mutateAsync(tagId);
      onChanged?.();
      return undefined;
    } catch (error) {
      return tagErrorOf(error, 'tag.name_taken');
    }
  };
  const errorOf = (error: unknown): TagEditorError => {
    const trashed = itemInTrashOf(error);
    return trashed === undefined
      ? tagErrorOf(error, 'tag.name_taken')
      : {
          message: `A tag named “${trashed.name}” is in the trash.`,
          restore: { label: 'Restore it', onRestore: () => restore(trashed.id) },
        };
  };

  if (tags.data === undefined) {
    return (
      <p className={clsx(styles.message)} role={tags.isError ? 'alert' : undefined}>
        {tags.isError ? 'The tags couldn’t be loaded. Try again later.' : 'Loading…'}
      </p>
    );
  }

  return (
    <>
      <TagEditor
        label="Task tags"
        tags={tags.data}
        addLabel="New task tag"
        defaultColor="blue"
        onSave={async (values, tag) => {
          if (tag !== undefined) {
            return changeTag(
              tag,
              values,
              tag.version,
              async (changed) => {
                await changes.update.mutateAsync({ id: tag.id, changes: changed });
                onChanged?.();
              },
              'tag.name_taken',
              () => void tags.refetch(),
              errorOf,
            );
          }
          try {
            await changes.create.mutateAsync(values);
            onChanged?.();
            return undefined;
          } catch (error) {
            return tagErrorOf(error, 'tag.name_taken');
          }
        }}
        onDelete={(tag) => {
          setFailure(undefined);
          changes.remove.mutate(tag.id, {
            onSuccess: () => {
              onChanged?.();
              offerUndo({
                message: `“${tag.name}” moved to the trash`,
                undo: () => {
                  void restore(tag.id).then((error) => {
                    setFailure(error?.message);
                  });
                },
              });
            },
            onError: (error) => {
              setFailure(tagErrorOf(error, 'tag.name_taken').message);
            },
          });
        }}
      />
      {failure !== undefined && <Alert>{failure}</Alert>}
    </>
  );
}

/** A tag as the server returns it, with the version its edits are compared with (§9.1). */
interface VersionedTag extends EditableTag {
  version: number;
}

/**
 * Sends the fields of a tag the user changed, with `version`. When someone else changed the tag
 * since, the error lists their changes, and Overwrite sends the same fields with the version it
 * has now, so a field the user didn't change keeps the other change (requirements §9.1).
 */
async function changeTag(
  tag: VersionedTag,
  values: TagEditorValues,
  version: number,
  send: (changes: Partial<TagEditorValues> & { version: number }) => Promise<unknown>,
  nameTaken: string,
  reload: () => void,
  errorOf: (error: unknown) => TagEditorError = (error) => tagErrorOf(error, nameTaken),
): Promise<TagEditorError | undefined> {
  try {
    await send({
      version,
      ...(values.name !== tag.name ? { name: values.name } : {}),
      ...(values.color !== tag.color ? { color: values.color } : {}),
    });
    return undefined;
  } catch (error) {
    const current = conflictOf(error) as VersionedTag | undefined;
    if (current === undefined) {
      return errorOf(error);
    }
    return {
      message: 'Someone else changed this tag in the meantime.',
      conflict: {
        changes: tagConflictChanges(tag, current),
        onReload: reload,
        onOverwrite: () =>
          changeTag(tag, values, current.version, send, nameTaken, reload, errorOf),
      },
    };
  }
}

/** The tag's fields that someone else changed since the user started editing it. */
function tagConflictChanges(opened: EditableTag, current: EditableTag): ConflictChange[] {
  const changes: ConflictChange[] = [];
  if (current.name !== opened.name) {
    changes.push({ label: 'Name', value: <bdi>{current.name}</bdi> });
  }
  if (current.color !== opened.color) {
    changes.push({ label: 'Color', value: <ConflictColor color={current.color} /> });
  }
  return changes;
}

/** Why saving a tag failed: a taken name is the name's fault. */
function tagErrorOf(error: unknown, nameTaken: string): TagEditorError {
  if (error instanceof ApiError && error.code === nameTaken) {
    return { message: 'Another tag of this project already has this name.', isAboutName: true };
  }
  return {
    message:
      error instanceof ApiError
        ? (formErrorOf(error) ?? error.message)
        : 'Flowe can’t be reached. Check your connection and try again.',
  };
}

interface GeneralForm {
  name: string;
  description: string;
  color: AccentName;
}

function formOf(project: ProjectDetails): GeneralForm {
  return { name: project.name, description: project.description, color: project.color };
}

function sameForm(a: GeneralForm, b: GeneralForm): boolean {
  return a.name === b.name && a.description === b.description && a.color === b.color;
}

/** The name, the key, shown but locked (requirements §7.1), the description and the color. */
function GeneralSection({
  projectKey,
  value,
  error,
  onChange,
  onSubmit,
}: {
  projectKey: string;
  value: GeneralForm;
  error: Error | null;
  onChange: (value: GeneralForm) => void;
  onSubmit: () => void;
}) {
  return (
    <Form
      id={formId}
      fieldErrors={fieldErrorsOf(error)}
      onSubmit={onSubmit}
      className={clsx(styles.form)}
    >
      <TextField
        name="name"
        label="Name"
        compact
        value={value.name}
        onChange={(name) => {
          onChange({ ...value, name });
        }}
        maxLength={limits.ProjectChanges.name.maxLength}
        isRequired
      />
      <TextField label="Project key" compact value={projectKey} locked />
      <MarkdownEditor
        label="Description"
        name="description"
        value={value.description}
        onChange={(description) => {
          onChange({ ...value, description });
        }}
        placeholder="What is this project about?"
        maxLength={limits.ProjectChanges.description.maxLength}
      />
      <ColorPicker
        label="Color"
        value={value.color}
        onChange={(color) => {
          onChange({ ...value, color });
        }}
        preview={
          <span className={clsx(styles.preview, accentClass(value.color))} aria-hidden>
            <ProjectIcon size={24} />
          </span>
        }
      />
    </Form>
  );
}

/**
 * "Unsaved changes" while the form differs from the project, or why saving failed; a conflict has
 * its own notice above the form.
 */
function SaveStatus({ error, isDirty }: { error: Error | null; isDirty: boolean }) {
  const message = conflictOf(error) === undefined ? formErrorOf(error) : undefined;
  if (message !== undefined) {
    return <Alert>{message}</Alert>;
  }
  return isDirty ? (
    <span className={clsx(styles.unsaved)}>
      <span className={clsx(styles.unsavedDot)} aria-hidden />
      Unsaved changes
    </span>
  ) : null;
}

/** The project's fields that someone else changed since the user opened them (requirements §9.1). */
function projectConflictChanges(opened: ProjectDetails, current: ProjectDetails): ConflictChange[] {
  const changes: ConflictChange[] = [];
  if (current.name !== opened.name) {
    changes.push({ label: 'Name', value: <bdi>{current.name}</bdi> });
  }
  if (current.description !== opened.description) {
    changes.push(
      current.description === ''
        ? { label: 'Description', value: 'None' }
        : {
            label: 'Description',
            value: 'Show',
            details: <MarkdownPreview markdown={current.description} />,
          },
    );
  }
  if (current.color !== opened.color) {
    changes.push({ label: 'Color', value: <ConflictColor color={current.color} /> });
  }
  return changes;
}
