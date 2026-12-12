// SPDX-License-Identifier: AGPL-3.0-or-later

import { createContext, useContext } from 'react';
import type { BoardTag } from './api';

const TagsContext = createContext<ReadonlyMap<string, BoardTag>>(new Map());

/** The board's tags by ID, which task cards name their tags by (requirements §8.6). */
export const BoardTagsProvider = TagsContext.Provider;

export function useBoardTags(): ReadonlyMap<string, BoardTag> {
  return useContext(TagsContext);
}
