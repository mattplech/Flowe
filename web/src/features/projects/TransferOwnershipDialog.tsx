// SPDX-License-Identifier: AGPL-3.0-or-later

import { useQuery } from '@tanstack/react-query';
import clsx from 'clsx';
import { useState } from 'react';
import { Alert, Button, Dialog, DialogButtons, DialogStatus, Select } from '../../shared/ui';
import { isReauthenticationCancelled } from '../auth';
import { useTransferOwnership } from './api';
import { messageOf } from './ConfirmDialog';
import { membersQuery, roleLabels } from './membersApi';
import styles from './ProjectSettingsDialog.module.css';

/**
 * "Transfer ownership?" (requirements §7.1, §8.11): the Owner picks another member, who becomes
 * the Owner, and becomes an Admin. The server asks for the password first when the last
 * confirmation is older than 15 minutes (requirements §6.4).
 */
export function TransferOwnershipDialog({
  project,
  currentUserId,
  onClose,
  onTransferred,
}: {
  project: { key: string; name: string };
  currentUserId: string;
  onClose: () => void;
  onTransferred: () => void;
}) {
  const members = useQuery(membersQuery(project.key));
  const others = (members.data ?? []).filter((member) => member.id !== currentUserId);
  const [chosen, setChosen] = useState<string>();
  const newOwner = chosen ?? others[0]?.id;
  const transfer = useTransferOwnership(project.key);
  const error = isReauthenticationCancelled(transfer.error) ? undefined : transfer.error;

  return (
    <Dialog
      title="Transfer ownership?"
      isOpen
      onClose={onClose}
      phoneSheet="bottom"
      className={clsx(styles.confirm)}
      footer={
        <>
          <DialogStatus>{error != null && <Alert>{messageOf(error)}</Alert>}</DialogStatus>
          <DialogButtons>
            <Button variant="secondary" onPress={onClose}>
              Cancel
            </Button>
            <Button
              isDisabled={newOwner === undefined || transfer.isPending}
              onPress={() => {
                if (newOwner !== undefined) {
                  transfer.mutate(newOwner, { onSuccess: onTransferred });
                }
              }}
            >
              Transfer ownership
            </Button>
          </DialogButtons>
        </>
      }
    >
      <p className={clsx(styles.confirmText)}>
        Choose the member who becomes the Owner of <bdi>{project.name}</bdi>. You become an Admin
        and can no longer change the project settings.
      </p>
      {newOwner === undefined ? (
        <p className={clsx(styles.confirmText)} role={members.isError ? 'alert' : undefined}>
          {members.isError
            ? 'The members couldn’t be loaded. Try again later.'
            : members.isPending
              ? 'Loading…'
              : 'The project has no other members. Invite someone first.'}
        </p>
      ) : (
        <Select
          label="New Owner"
          options={others.map((member) => ({
            id: member.id,
            label: `${member.displayName} · ${roleLabels[member.role]}`,
          }))}
          value={newOwner}
          onChange={setChosen}
        />
      )}
    </Dialog>
  );
}
