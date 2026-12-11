// SPDX-License-Identifier: AGPL-3.0-or-later

import { useSuspenseQuery } from '@tanstack/react-query';
import { Link, useNavigate } from '@tanstack/react-router';
import { Controller, useForm } from 'react-hook-form';
import { limits } from '../../shared/api';
import { Alert, Button, Form, PasswordField, TextField } from '../../shared/ui';
import { AnonymousPage } from './AnonymousPage';
import styles from './AnonymousPage.module.css';
import { systemStatusQuery, useSignIn, type SignInRequest } from './api';
import { fieldErrorsOf, formErrorOf } from '../../shared/api';
import { safeReturnUrl } from './returnUrl';

export interface SignInPageProps {
  /** The page to return to afterwards; anything but a path on this site is ignored. */
  returnUrl?: string | undefined;
  /** Filled in after setup, so the new Super Admin only types the password. */
  username?: string | undefined;
}

/**
 * Sign-in with username and password (requirements §6.4). Every failure shows the same message.
 * While registration is open, it offers "Create account" (requirements §6.3). In demo mode, it
 * says where the demo accounts are listed; the server never sends them (requirements §4.6).
 */
export function SignInPage({ returnUrl, username = '' }: SignInPageProps) {
  const navigate = useNavigate();
  const signIn = useSignIn();
  const { registration, demo } = useSuspenseQuery(systemStatusQuery).data;
  const { control, handleSubmit } = useForm<SignInRequest>({
    defaultValues: { username, password: '' },
  });
  const formError = formErrorOf(signIn.error);

  // The error, if any, is shown from the mutation's state; navigating is the only thing left to do.
  const submit = handleSubmit((values) => {
    signIn.mutate(values, { onSuccess: () => void navigate({ href: safeReturnUrl(returnUrl) }) });
  });

  return (
    <AnonymousPage
      title="Sign in"
      intro={
        demo
          ? 'This is a demo with sample data. The demo accounts and their password are in the README and in the app’s log.'
          : undefined
      }
    >
      <Form fieldErrors={fieldErrorsOf(signIn.error)} onSubmit={() => void submit()}>
        {formError !== undefined && <Alert>{formError}</Alert>}
        <Controller
          name="username"
          control={control}
          render={({ field }) => (
            <TextField
              {...field}
              label="Username"
              autoComplete="username"
              maxLength={limits.SignIn.username.maxLength}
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
              autoComplete="current-password"
              maxLength={limits.SignIn.password.maxLength}
              isRequired
            />
          )}
        />
        <Button type="submit" isDisabled={signIn.isPending} className={styles.submit}>
          Sign in
        </Button>
      </Form>
      {registration === 'open' && (
        <p className={styles.switch}>
          No account yet?{' '}
          <Link to="/register" className={styles.switchLink}>
            Create account
          </Link>
        </p>
      )}
    </AnonymousPage>
  );
}
