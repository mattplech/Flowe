// SPDX-License-Identifier: AGPL-3.0-or-later

import { useSuspenseQuery } from '@tanstack/react-query';
import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { fieldErrorsOf, formErrorOf, limits } from '../../shared/api';
import {
  Alert,
  Button,
  Dialog,
  DialogButtons,
  DialogStatus,
  Form,
  PasswordField,
} from '../../shared/ui';
import { sessionQuery, useReauthenticate } from './api';
import {
  isReauthenticationRequired,
  ReauthenticationCancelled,
  ReauthenticationContext,
  type WithReauthentication,
} from './reauthentication';
import styles from './ReauthenticationDialog.module.css';

interface Pending {
  action: string;
  resolve: () => void;
  reject: (error: unknown) => void;
}

/**
 * Lets any page run a sensitive action through {@link useReauthentication}: when the server asks
 * for a recent re-authentication, the "Confirm it's you" dialog asks for the password and the
 * action is sent again (requirements §6.4). Until 2FA arrives with step 8, the password is the
 * only way.
 */
export function ReauthenticationProvider({ children }: { children: ReactNode }) {
  const [pending, setPending] = useState<Pending>();
  const pendingRef = useRef<Pending>(undefined);

  const withReauthentication = useCallback<WithReauthentication>(async (action, request) => {
    try {
      return await request();
    } catch (error) {
      if (!isReauthenticationRequired(error)) {
        throw error;
      }
    }

    await new Promise<void>((resolve, reject) => {
      // A second request while the dialog is open waits for the same answer.
      pendingRef.current?.reject(new ReauthenticationCancelled());
      const next = { action, resolve, reject };
      pendingRef.current = next;
      setPending(next);
    });
    return request();
  }, []);

  const settle = (outcome: 'confirmed' | 'cancelled') => {
    const current = pendingRef.current;
    pendingRef.current = undefined;
    setPending(undefined);
    if (outcome === 'confirmed') {
      current?.resolve();
    } else {
      current?.reject(new ReauthenticationCancelled());
    }
  };

  return (
    <ReauthenticationContext value={withReauthentication}>
      {children}
      {pending !== undefined && (
        <ReauthenticationDialog
          action={pending.action}
          onConfirmed={() => {
            settle('confirmed');
          }}
          onCancel={() => {
            settle('cancelled');
          }}
        />
      )}
    </ReauthenticationContext>
  );
}

/** "Confirm it's you" from the design: the password, and who is signed in. */
function ReauthenticationDialog({
  action,
  onConfirmed,
  onCancel,
}: {
  action: string;
  onConfirmed: () => void;
  onCancel: () => void;
}) {
  const { user } = useSuspenseQuery(sessionQuery).data;
  const reauthenticate = useReauthenticate();
  const { control, handleSubmit } = useForm({ defaultValues: { password: '' } });
  const formError = formErrorOf(reauthenticate.error);
  const formId = 'reauthentication-form';
  const fieldsRef = useRef<HTMLDivElement>(null);

  // The password is all the dialog asks for, so typing can start at once.
  useEffect(() => {
    fieldsRef.current?.querySelector('input')?.focus();
  }, []);

  const submit = handleSubmit(({ password }) => {
    reauthenticate.mutate(password, { onSuccess: onConfirmed });
  });

  return (
    <Dialog
      title="Confirm it’s you"
      isOpen
      onClose={onCancel}
      phoneSheet="bottom"
      className={styles.dialog}
      footer={
        <>
          <DialogStatus>{formError !== undefined && <Alert>{formError}</Alert>}</DialogStatus>
          <DialogButtons>
            <Button variant="secondary" onPress={onCancel}>
              Cancel
            </Button>
            <Button type="submit" form={formId} isDisabled={reauthenticate.isPending}>
              Confirm
            </Button>
          </DialogButtons>
        </>
      }
    >
      <Form
        id={formId}
        fieldErrors={fieldErrorsOf(reauthenticate.error)}
        onSubmit={() => void submit()}
      >
        <p className={styles.text}>
          {action} needs your password. You won’t be asked again for 15 minutes.
        </p>
        <p className={styles.who}>
          Signed in as <bdi>{user.displayName}</bdi> (@{user.username})
        </p>
        <div ref={fieldsRef}>
          <Controller
            name="password"
            control={control}
            render={({ field }) => (
              <PasswordField
                {...field}
                label="Password"
                compact
                autoComplete="current-password"
                maxLength={limits.Reauthenticate.password.maxLength}
                isRequired
              />
            )}
          />
        </div>
      </Form>
    </Dialog>
  );
}
