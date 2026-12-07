// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import type { ReactNode } from 'react';
import { Form as AriaForm } from 'react-aria-components';
import styles from './Form.module.css';

export interface FormProps {
  /** For a submit button outside the form, such as in a dialog's footer. */
  id?: string;
  className?: string | undefined;
  /** The server's errors, by field name; each field shows its own. */
  fieldErrors?: Record<string, string[]>;
  onSubmit: () => void;
  children: ReactNode;
}

/**
 * A form whose rules the server checks: it reports every invalid field at once (requirements
 * §5.5), so the browser's own validation would only repeat it, differently worded.
 */
export function Form({ id, className, fieldErrors = {}, onSubmit, children }: FormProps) {
  return (
    <AriaForm
      {...(id === undefined ? {} : { id })}
      className={clsx(styles.form, className)}
      validationBehavior="aria"
      validationErrors={fieldErrors}
      onSubmit={(event) => {
        event.preventDefault();
        onSubmit();
      }}
    >
      {children}
    </AriaForm>
  );
}
