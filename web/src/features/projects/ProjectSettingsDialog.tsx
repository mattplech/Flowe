// SPDX-License-Identifier: AGPL-3.0-or-later

import { useQuery } from '@tanstack/react-query';
import clsx from 'clsx';
import { useState, type Key } from 'react';
import { Tab, TabList, TabPanel, Tabs } from 'react-aria-components';
import { ApiError, fieldErrorsOf, formErrorOf, limits } from '../../shared/api';
import {
  accentClass,
  Alert,
  AlertIcon,
  Button,
  ColorPicker,
  Dialog,
  DialogButtons,
  DialogStatus,
  Form,
  MarkdownEditor,
  phoneQuery,
  ProjectIcon,
  SettingsIcon,
  TextField,
  useMediaQuery,
  type AccentName,
} from '../../shared/ui';
import { projectDetailsQuery, useUpdateProject, type ProjectDetails } from './api';
import { DeleteProjectDialog } from './DeleteProjectDialog';
import { ProjectBadge } from './ProjectBadge';
import styles from './ProjectSettingsDialog.module.css';
import { TransferOwnershipDialog } from './TransferOwnershipDialog';

const formId = 'project-settings';

type Section = 'general' | 'danger';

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
}

/**
 * The project settings (requirements §7.1), for users with ManageProject: General, with the name,
 * description and color, the key shown but locked; and the Danger zone, with ownership transfer and
 * deletion. Project tags and task tags join them with step 5, and with the task tags, users with
 * ManageTags alone. Desktops list the sections on the left; phones show them as tabs above.
 * Saving General closes the settings and returns to Project details.
 *
 * While General has unsaved changes, Esc and a click beside the dialog don't close it, so a slip
 * can't lose them; the close button and Cancel do.
 */
export function ProjectSettingsDialog({
  project,
  currentUserId,
  onClose,
  onSaved,
  onOwnershipTransferred,
  onDeleted,
}: ProjectSettingsDialogProps) {
  const details = useQuery(projectDetailsQuery(project.key));
  const isPhone = useMediaQuery(phoneQuery);
  const [section, setSection] = useState<Section>('general');
  const [form, setForm] = useState<GeneralForm>();
  const [confirming, setConfirming] = useState<'transfer' | 'delete'>();
  const update = useUpdateProject(project.key);
  const shown = details.data ?? project;

  const base = details.data === undefined ? undefined : formOf(details.data);
  const current = form ?? base;
  const isDirty = base !== undefined && current !== undefined && !sameForm(base, current);

  const save = () => {
    if (details.data === undefined || current === undefined || base === undefined) {
      return;
    }
    update.mutate(
      {
        version: details.data.version,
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
                <SaveStatus error={update.error} isDirty={isDirty} onReload={reload} />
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
            selectedKey={section}
            onSelectionChange={(key: Key) => {
              setSection(key === 'danger' ? 'danger' : 'general');
            }}
            className={clsx(styles.layout)}
          >
            <TabList aria-label="Sections" className={clsx(styles.sections)}>
              <Tab id="general" className={clsx(styles.section)}>
                <SettingsIcon size={16} aria-hidden className={clsx(styles.sectionIcon)} />
                General
              </Tab>
              <Tab id="danger" className={clsx(styles.section, styles.dangerSection)}>
                <AlertIcon size={16} aria-hidden className={clsx(styles.sectionIcon)} />
                Danger zone
              </Tab>
            </TabList>
            <TabPanel id="general" className={clsx(styles.panel)}>
              <h3 className={clsx(styles.heading)}>General</h3>
              <GeneralSection
                projectKey={details.data.key}
                value={current}
                error={update.error}
                onChange={setForm}
                onSubmit={save}
              />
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

/** "Unsaved changes" while the form differs from the project, or why saving failed. */
function SaveStatus({
  error,
  isDirty,
  onReload,
}: {
  error: Error | null;
  isDirty: boolean;
  onReload: () => void;
}) {
  if (error instanceof ApiError && error.code === 'concurrency.conflict') {
    return (
      <Alert>
        Someone else changed these settings in the meantime. Reload to see their change; yours will
        be lost.{' '}
        <Button variant="quiet" onPress={onReload}>
          Reload
        </Button>
      </Alert>
    );
  }
  const message = formErrorOf(error);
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
