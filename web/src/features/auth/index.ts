// SPDX-License-Identifier: AGPL-3.0-or-later

export {
  sessionQuery,
  systemStatusQuery,
  useSignOut,
  type CurrentSession,
  type SystemPermission,
} from './api';
export {
  requireSetupRequired,
  requireSignedIn,
  requireSignedOut,
  requireSystemPermission,
} from './guards';
export {
  isReauthenticationCancelled,
  ReauthenticationCancelled,
  useReauthentication,
  type WithReauthentication,
} from './reauthentication';
export { ReauthenticationProvider } from './ReauthenticationProvider';
export { RegisterPage } from './RegisterPage';
export { safeReturnUrl } from './returnUrl';
export { SetupPage } from './SetupPage';
export { SignInPage, type SignInPageProps } from './SignInPage';
export { SiteFooter, useSourceCodeUrl } from './SiteFooter';
