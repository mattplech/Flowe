// SPDX-License-Identifier: AGPL-3.0-or-later

import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api, unwrap, type components } from '../../shared/api';
import { sessionQuery, type CurrentSession } from '../auth';

export type CurrentUser = components['schemas']['CurrentUser'];
export type Preferences = components['schemas']['Preferences'];
export type PreferenceChanges = components['schemas']['UpdatePreferences'];

/** The square of the original image the avatar shows, in the image's pixels as it is displayed. */
export interface AvatarCrop {
  x: number;
  y: number;
  size: number;
}

/**
 * Every change of the user's own settings answers with the user as they are now, which replaces
 * the session's copy: the header's avatar and name and the applied preferences follow at once.
 */
function useReplaceCurrentUser() {
  const queryClient = useQueryClient();
  return (user: CurrentUser) => {
    queryClient.setQueryData<CurrentSession>(sessionQuery.queryKey, (session) =>
      session === undefined ? session : { ...session, user },
    );
  };
}

export function useUpdateProfile() {
  const replace = useReplaceCurrentUser();
  return useMutation({
    mutationFn: (displayName: string) =>
      unwrap(api.PATCH('/api/v1/me/profile', { body: { displayName } })),
    onSuccess: replace,
  });
}

/**
 * Regional settings apply as soon as they're chosen (requirements §13.3): the
 * session's copy changes before the server answers, and goes back if the server refuses. Changes
 * reach the server in the order they were made.
 */
export function useUpdatePreferences() {
  const queryClient = useQueryClient();
  const replace = useReplaceCurrentUser();
  return useMutation({
    scope: { id: 'preferences' },
    mutationFn: (changes: PreferenceChanges) =>
      unwrap(api.PATCH('/api/v1/me/preferences', { body: changes })),
    onMutate: (changes) => {
      const before = queryClient.getQueryData<CurrentSession>(sessionQuery.queryKey);
      if (before !== undefined) {
        const preferences = { ...before.user.preferences };
        for (const [key, value] of Object.entries(changes)) {
          if (value !== null) {
            Object.assign(preferences, { [key]: value });
          }
        }
        queryClient.setQueryData<CurrentSession>(sessionQuery.queryKey, {
          ...before,
          user: { ...before.user, preferences },
        });
      }
      return { before };
    },
    onError: (_error, _changes, context) => {
      if (context?.before !== undefined) {
        queryClient.setQueryData(sessionQuery.queryKey, context.before);
      }
    },
    onSuccess: replace,
  });
}

/** Sends the original image and the chosen square; the server crops it (ADR 0019). */
export function useUploadAvatar() {
  const replace = useReplaceCurrentUser();
  return useMutation({
    mutationFn: ({ file, crop }: { file: Blob; crop: AvatarCrop }) => {
      const form = new FormData();
      form.append('file', file);
      form.append('cropX', String(crop.x));
      form.append('cropY', String(crop.y));
      form.append('cropSize', String(crop.size));
      return unwrap(
        api.PUT('/api/v1/me/avatar', {
          // The form is sent as it is; the browser sets its boundary.
          body: { file: '', cropX: crop.x, cropY: crop.y, cropSize: crop.size },
          bodySerializer: () => form,
        }),
      );
    },
    onSuccess: replace,
  });
}

export function useRemoveAvatar() {
  const replace = useReplaceCurrentUser();
  return useMutation({
    mutationFn: () => unwrap(api.DELETE('/api/v1/me/avatar')),
    onSuccess: replace,
  });
}
