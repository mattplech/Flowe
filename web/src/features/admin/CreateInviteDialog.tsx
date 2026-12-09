// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useRef, useState } from 'react';
import { Input, Label, TextField as AriaTextField } from 'react-aria-components';
import { isReauthenticationCancelled } from '../auth';
import { formErrorOf } from '../../shared/api';
import { formatDate, useRegionalSettings } from '../../shared/lib';
import {
  Alert,
  Button,
  Dialog,
  DialogButtons,
  DialogStatus,
  LockIcon,
  Select,
  type SelectOption,
} from '../../shared/ui';
import { useCreateInviteLink, type NewInviteLink } from './api';
import { copyText } from './copyText';
import styles from './InviteDialog.module.css';

/** The expiry presets of requirements §6.3; 7 days by default. */
const expiries: readonly SelectOption<number>[] = [1, 3, 7, 14, 30].map((days) => ({
  id: days,
  label: days === 1 ? '1 day' : `${String(days)} days`,
}));

/**
 * Creates an invite link in two steps: the expiry, then the link to copy. Flowe keeps only a hash
 * of the link, so it is shown this once (requirements §14.3); while it is shown, Esc and a click
 * beside the dialog don't close it, so a slip can't lose it.
 */
export function CreateInviteDialog({ onClose }: { onClose: () => void }) {
  const create = useCreateInviteLink();
  const [days, setDays] = useState(7);
  const [created, setCreated] = useState<NewInviteLink>();
  const error = isReauthenticationCancelled(create.error) ? undefined : formErrorOf(create.error);

  if (created !== undefined) {
    return <CreatedStep link={created} onClose={onClose} />;
  }

  return (
    <Dialog
      title="Create invite link"
      isOpen
      onClose={onClose}
      className={styles.dialog}
      phoneSheet="bottom"
      footer={
        <>
          <DialogStatus>{error !== undefined && <Alert>{error}</Alert>}</DialogStatus>
          <DialogButtons>
            <Button variant="secondary" onPress={onClose}>
              Cancel
            </Button>
            <Button
              isDisabled={create.isPending}
              onPress={() => {
                create.mutate(days, { onSuccess: setCreated });
              }}
            >
              Create link
            </Button>
          </DialogButtons>
        </>
      }
    >
      <p className={styles.text}>
        The link lets one person create an account, once. You’ll copy it in the next step.
      </p>
      <div className={styles.field}>
        <span className={styles.label} aria-hidden="true">
          Expires after
        </span>
        <Select
          aria-label="Expires after"
          options={expiries}
          value={days}
          onChange={setDays}
          className={styles.expiry}
        />
      </div>
    </Dialog>
  );
}

function CreatedStep({ link, onClose }: { link: NewInviteLink; onClose: () => void }) {
  const regional = useRegionalSettings();
  const [copied, setCopied] = useState(false);
  const fieldRef = useRef<HTMLInputElement>(null);

  const copy = async () => {
    if (fieldRef.current !== null) {
      setCopied(await copyText(fieldRef.current));
    }
  };

  return (
    <Dialog
      title="Invite link created"
      isOpen
      onClose={onClose}
      isKeyboardDismissDisabled
      className={styles.dialog}
      phoneSheet="bottom"
      footer={
        <DialogButtons>
          <Button onPress={onClose}>Done</Button>
        </DialogButtons>
      }
    >
      <p className={styles.text}>
        Copy the link now and send it to the person you’re inviting. Flowe keeps only a fingerprint
        of it, so it can’t show the link again.
      </p>
      <div className={styles.linkRow}>
        <AriaTextField value={link.url} isReadOnly className={clsx(styles.linkField)}>
          <Label className={styles.label}>Invite link</Label>
          <span className={styles.linkInput}>
            <Input
              ref={fieldRef}
              className={clsx(styles.input)}
              onFocus={(event) => {
                event.currentTarget.select();
              }}
            />
            <LockIcon size={16} className={styles.lock} />
          </span>
        </AriaTextField>
        <Button variant="secondary" className={styles.copy} onPress={() => void copy()}>
          {copied ? 'Copied' : 'Copy'}
        </Button>
      </div>
      <p className={styles.note}>Works once. Expires on {formatDate(link.expiresAt, regional)}.</p>
    </Dialog>
  );
}
