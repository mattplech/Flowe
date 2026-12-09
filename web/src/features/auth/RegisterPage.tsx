// SPDX-License-Identifier: AGPL-3.0-or-later

import { useSuspenseQuery } from '@tanstack/react-query';
import { Link, useNavigate } from '@tanstack/react-router';
import { useEffect, useRef, useState } from 'react';
import { Controller, useForm, useWatch } from 'react-hook-form';
import { ApiError, fieldErrorsOf, formErrorOf, limits } from '../../shared/api';
import { Alert, Button, Form, PasswordField, TextField } from '../../shared/ui';
import { AnonymousPage } from './AnonymousPage';
import styles from './AnonymousPage.module.css';
import { systemStatusQuery, useCheckInviteLink, useRegister, type RegisterRequest } from './api';
import { inviteTokenOf } from './inviteToken';
import { PasswordStrengthMeter } from './PasswordStrengthMeter';
import { usePasswordStrength } from './usePasswordStrength';

type RegisterForm = Pick<RegisterRequest, 'username' | 'displayName' | 'password'>;

/**
 * Registration (requirements §6.3). With a usable invite link, or while registration is open, the
 * page creates an account; otherwise it explains that registration is by invitation only, the same
 * way for a missing, expired, used or revoked link. The link's token is read from the address,
 * where it stays, so a reload keeps the invitation (ADR 0044); it travels only in request bodies
 * (ADR 0029). Afterwards the new user signs in with the username filled in.
 */
export function RegisterPage() {
  const registration = useSuspenseQuery(systemStatusQuery).data.registration;
  const [token] = useState(() => inviteTokenOf(globalThis.location.hash));
  const check = useCheckInviteLink();
  const checked = useRef(false);

  useEffect(() => {
    if (token !== undefined && !checked.current) {
      checked.current = true;
      check.mutate(token);
    }
  }, [token, check]);

  const register = useRegister();
  const linkUsedMeanwhile =
    register.error instanceof ApiError && register.error.code === 'registration.invitation_only';
  const isInvited = token !== undefined && check.data === true && !linkUsedMeanwhile;

  if (token !== undefined && check.isIdle) {
    return null;
  }
  if (check.isPending) {
    return <AnonymousPage title="Create your account" intro="Checking your invite link…" />;
  }
  if (!isInvited && (registration === 'inviteOnly' || linkUsedMeanwhile)) {
    return <InvitationOnly error={check.error} />;
  }
  return <RegistrationForm inviteToken={isInvited ? token : undefined} register={register} />;
}

function RegistrationForm({
  inviteToken,
  register,
}: {
  inviteToken: string | undefined;
  register: ReturnType<typeof useRegister>;
}) {
  const navigate = useNavigate();
  const { control, handleSubmit } = useForm<RegisterForm>({
    defaultValues: { username: '', displayName: '', password: '' },
  });
  const [username, displayName, password] = useWatch({
    control,
    name: ['username', 'displayName', 'password'],
  });
  const strength = usePasswordStrength(password, [username, displayName]);
  const formError = formErrorOf(register.error);

  const submit = handleSubmit((values) => {
    const timeZone = Intl.DateTimeFormat().resolvedOptions().timeZone;
    register.mutate(
      { ...values, timeZone, inviteToken: inviteToken ?? null },
      { onSuccess: () => void navigate({ to: '/sign-in', search: { username: values.username } }) },
    );
  });

  return (
    <AnonymousPage
      title="Create your account"
      intro={
        inviteToken === undefined
          ? 'Create an account on this Flowe. You sign in with your username and password.'
          : 'You’ve been invited to Flowe. Choose how you sign in and how others see you.'
      }
    >
      <Form fieldErrors={fieldErrorsOf(register.error)} onSubmit={() => void submit()}>
        {formError !== undefined && <Alert>{formError}</Alert>}
        <Controller
          name="username"
          control={control}
          render={({ field }) => (
            <TextField
              {...field}
              label="Username"
              description="Letters A–Z and digits only. You sign in with it."
              autoComplete="username"
              maxLength={limits.Register.username.maxLength}
              isRequired
            />
          )}
        />
        <Controller
          name="displayName"
          control={control}
          render={({ field }) => (
            <TextField
              {...field}
              label="Display name"
              description="Your name as others see it."
              autoComplete="name"
              maxLength={limits.Register.displayName.maxLength}
              isRequired
            />
          )}
        />
        <Controller
          name="password"
          control={control}
          render={({ field }) => (
            <PasswordField
              {...field}
              label="Password"
              description={`At least ${String(limits.Register.password.minLength)} characters, and not easy to guess. A few unrelated words work well.`}
              autoComplete="new-password"
              maxLength={limits.Register.password.maxLength}
              isRequired
            />
          )}
        />
        <PasswordStrengthMeter strength={strength} />
        <Button type="submit" isDisabled={register.isPending} className={styles.submit}>
          Create account
        </Button>
      </Form>
      <p className={styles.switch}>
        Already have an account?{' '}
        <Link to="/sign-in" className={styles.switchLink}>
          Sign in
        </Link>
      </p>
    </AnonymousPage>
  );
}

/** Missing, expired, used and revoked links all get this page (requirements §6.3). */
function InvitationOnly({ error }: { error: unknown }) {
  const navigate = useNavigate();
  const message = error === null ? undefined : formErrorOf(error);
  return (
    <AnonymousPage
      title="Registration is by invitation only"
      intro="To create an account, you need an invite link from someone who manages invites on this Flowe."
    >
      {message !== undefined && <Alert>{message}</Alert>}
      <Button
        variant="secondary"
        className={styles.submit}
        onPress={() => void navigate({ to: '/sign-in' })}
      >
        Go to sign-in
      </Button>
    </AnonymousPage>
  );
}
