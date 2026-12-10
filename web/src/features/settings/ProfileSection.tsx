// SPDX-License-Identifier: AGPL-3.0-or-later

import { useSuspenseQuery } from '@tanstack/react-query';
import { useRef, useState } from 'react';
import { fieldErrorsOf, formErrorOf, limits } from '../../shared/api';
import { Alert, Avatar, Button, Form, TextField } from '../../shared/ui';
import { sessionQuery } from '../auth';
import { useRemoveAvatar, useUpdateProfile, useUploadAvatar } from './api';
import { AvatarCropDialog } from './AvatarCropDialog';
import { SectionHeading, SettingsCard } from './SettingsPage';
import styles from './ProfileSection.module.css';

/**
 * Profile (requirements §13.3): the avatar, uploaded, cropped and removed, and the display name,
 * saved with Save. The username is shown but can't be changed here (requirements §6.1).
 */
export function ProfileSection() {
  return (
    <>
      <SectionHeading title="Profile" description="How others see you in Flowe." />
      <AvatarCard />
      <NameCard />
    </>
  );
}

function AvatarCard() {
  const { user } = useSuspenseQuery(sessionQuery).data;
  const upload = useUploadAvatar();
  const remove = useRemoveAvatar();
  const input = useRef<HTMLInputElement>(null);
  const [chosen, setChosen] = useState<{ file: File; url: string }>();
  const uploadError = fileErrorOf(upload.error);
  const removeError = formErrorOf(remove.error);

  const close = () => {
    if (chosen !== undefined) {
      URL.revokeObjectURL(chosen.url);
    }
    setChosen(undefined);
    upload.reset();
  };

  return (
    <SettingsCard title="Avatar" description="JPEG, PNG or WebP.">
      <div className={styles.avatarRow}>
        <Avatar user={user} size="profile" />
        <div className={styles.buttons}>
          <Button
            variant="secondary"
            onPress={() => {
              remove.reset();
              input.current?.click();
            }}
          >
            {user.avatar ? 'Change avatar' : 'Upload image'}
          </Button>
          {user.avatar && (
            <Button
              variant="secondary"
              isPending={remove.isPending}
              onPress={() => {
                remove.mutate();
              }}
            >
              Remove
            </Button>
          )}
        </div>
        {/* Chosen through the button; the server checks what the file really is. */}
        <input
          ref={input}
          type="file"
          accept="image/jpeg,image/png,image/webp"
          className={styles.fileInput}
          tabIndex={-1}
          aria-hidden="true"
          onChange={(event) => {
            const file = event.target.files?.[0];
            event.target.value = '';
            if (file !== undefined) {
              upload.reset();
              setChosen({ file, url: URL.createObjectURL(file) });
            }
          }}
        />
      </div>
      {removeError !== undefined && (
        <p className={styles.error} role="alert">
          {removeError}
        </p>
      )}
      {chosen !== undefined && (
        <AvatarCropDialog
          imageUrl={chosen.url}
          isSaving={upload.isPending}
          error={uploadError}
          onSave={(crop) => {
            upload.mutate({ file: chosen.file, crop }, { onSuccess: close });
          }}
          onClose={close}
        />
      )}
    </SettingsCard>
  );
}

function NameCard() {
  const { user } = useSuspenseQuery(sessionQuery).data;
  const update = useUpdateProfile();
  const [displayName, setDisplayName] = useState(user.displayName);
  const formError = formErrorOf(update.error);

  return (
    <SettingsCard title="Name">
      <Form
        className={styles.form}
        fieldErrors={fieldErrorsOf(update.error)}
        onSubmit={() => {
          update.mutate(displayName, {
            onSuccess: (saved) => {
              setDisplayName(saved.displayName);
            },
          });
        }}
      >
        <TextField
          label="Display name"
          compact
          name="displayName"
          description="Shown to everyone you work with. Spaces, accents and punctuation are fine."
          value={displayName}
          onChange={setDisplayName}
          maxLength={limits.UpdateProfile.displayName.maxLength}
          autoComplete="name"
        />
        <TextField
          label="Username"
          compact
          description="You sign in with it. Only an admin can change it."
          value={user.username}
          locked
        />
        {formError !== undefined && <Alert>{formError}</Alert>}
        <div className={styles.actions}>
          <Button type="submit" isPending={update.isPending}>
            Save
          </Button>
        </div>
      </Form>
    </SettingsCard>
  );
}

/** The server's reason for refusing an image (its type, size or pixels), or a general message. */
function fileErrorOf(error: unknown): string | undefined {
  const fields = fieldErrorsOf(error);
  return fields.file?.[0] ?? fields.crop?.[0] ?? formErrorOf(error);
}
