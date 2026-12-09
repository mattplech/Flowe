// SPDX-License-Identifier: AGPL-3.0-or-later

import { formErrorOf } from '../../shared/api';
import { formatDate, useRegionalSettings } from '../../shared/lib';
import { Alert, Button, Dialog, DialogButtons, DialogStatus } from '../../shared/ui';
import { useRevokeInviteLink, type ActiveInvite } from './api';
import styles from './InviteDialog.module.css';

/** Revoking an invite link needs confirmation, and deletes it (requirements §6.3, §8.11). */
export function RevokeInviteDialog({
  invite,
  onClose,
}: {
  invite: ActiveInvite;
  onClose: () => void;
}) {
  const regional = useRegionalSettings();
  const revoke = useRevokeInviteLink();
  const formError = formErrorOf(revoke.error);

  return (
    <Dialog
      title="Revoke this invite link?"
      isOpen
      onClose={onClose}
      phoneSheet="bottom"
      className={styles.dialog}
      footer={
        <>
          <DialogStatus>{formError !== undefined && <Alert>{formError}</Alert>}</DialogStatus>
          <DialogButtons>
            <Button variant="secondary" onPress={onClose}>
              Cancel
            </Button>
            <Button
              variant="danger"
              isDisabled={revoke.isPending}
              onPress={() => {
                revoke.mutate(invite.id, { onSuccess: onClose });
              }}
            >
              Revoke
            </Button>
          </DialogButtons>
        </>
      }
    >
      <p className={styles.text}>
        The link <bdi>{invite.createdBy.displayName}</bdi> created on{' '}
        {formatDate(invite.createdAt, regional)} is deleted. Nobody can create an account with it
        any more.
      </p>
    </Dialog>
  );
}
