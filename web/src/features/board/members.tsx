// SPDX-License-Identifier: AGPL-3.0-or-later

import { createContext, useContext } from 'react';
import type { BoardMember } from './api';

const MembersContext = createContext<ReadonlyMap<string, BoardMember>>(new Map());

/** The board's members by ID, which task cards name their assignees by (requirements §8.3). */
export const BoardMembersProvider = MembersContext.Provider;

export function useBoardMembers(): ReadonlyMap<string, BoardMember> {
  return useContext(MembersContext);
}
