// SPDX-License-Identifier: AGPL-3.0-or-later

import { useNavigate } from '@tanstack/react-router';
import { Controller, useForm, useWatch } from 'react-hook-form';
import { limits } from '../../shared/api';
import { Alert, Button, Form, PasswordField, TextField } from '../../shared/ui';
import { AnonymousPage } from './AnonymousPage';
import styles from './AnonymousPage.module.css';
import { useCompleteSetup, type CompleteSetupRequest } from './api';
import { fieldErrorsOf, formErrorOf } from '../../shared/api';
import { PasswordStrengthMeter } from './PasswordStrengthMeter';
import { browserRegion } from './browserRegion';
import { formatSetupCode } from './setupCode';
import { usePasswordStrength } from './usePasswordStrength';

type SetupForm = Omit<
  CompleteSetupRequest,
  'timeZone' | 'dateFormat' | 'timeFormat' | 'firstDayOfWeek'
>;

/**
 * First-run setup (requirements §6.2): the setup code from the app's log, and the first account,
 * which becomes the Super Admin. Its time zone and regional formats are the browser's (requirements §13.3). While the
 * password is typed, its strength shows under it; the server refuses one that is too easy to guess
 * (ADR 0036).
 */
export function SetupPage() {
  const navigate = useNavigate();
  const completeSetup = useCompleteSetup();
  const { control, handleSubmit } = useForm<SetupForm>({
    defaultValues: { setupCode: '', username: '', displayName: '', password: '' },
  });
  const [username, displayName, password] = useWatch({
    control,
    name: ['username', 'displayName', 'password'],
  });
  const strength = usePasswordStrength(password, [username, displayName]);
  const formError = formErrorOf(completeSetup.error);

  const submit = handleSubmit((values) => {
    completeSetup.mutate(
      { ...values, ...browserRegion() },
      { onSuccess: () => void navigate({ to: '/sign-in', search: { username: values.username } }) },
    );
  });

  return (
    <AnonymousPage
      title="Set up Flowe"
      intro="Enter the setup code from the app’s log, then create the first account. It becomes the Super Admin of this installation."
    >
      <Form fieldErrors={fieldErrorsOf(completeSetup.error)} onSubmit={() => void submit()}>
        {formError !== undefined && <Alert>{formError}</Alert>}
        <Controller
          name="setupCode"
          control={control}
          render={({ field }) => (
            <TextField
              {...field}
              onChange={(value) => {
                field.onChange(formatSetupCode(value, field.value));
              }}
              label="Setup code"
              description="It looks like XXXX-XXXX-XXXX. Each start of the app writes a new one to its log."
              autoComplete="off"
              isRequired
            />
          )}
        />
        <Controller
          name="username"
          control={control}
          render={({ field }) => (
            <TextField
              {...field}
              label="Username"
              description="Letters A–Z and digits only. You sign in with it."
              autoComplete="username"
              maxLength={limits.CompleteSetup.username.maxLength}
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
              maxLength={limits.CompleteSetup.displayName.maxLength}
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
              description={`At least ${String(limits.CompleteSetup.password.minLength)} characters, and not easy to guess. A few unrelated words work well.`}
              autoComplete="new-password"
              maxLength={limits.CompleteSetup.password.maxLength}
              isRequired
            />
          )}
        />
        <PasswordStrengthMeter strength={strength} />
        <Button type="submit" isDisabled={completeSetup.isPending} className={styles.submit}>
          Complete setup
        </Button>
      </Form>
    </AnonymousPage>
  );
}
