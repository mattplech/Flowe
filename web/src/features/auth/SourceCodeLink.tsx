// SPDX-License-Identifier: AGPL-3.0-or-later

import { useSuspenseQuery } from '@tanstack/react-query';
import { systemStatusQuery } from './api';

/**
 * The AGPL requires offering the source code of the running version to everyone who uses Flowe
 * over the network (requirements §13.2).
 */
export function useSourceCodeUrl(): string {
  return useSuspenseQuery(systemStatusQuery).data.sourceCodeUrl;
}

export function SourceCodeLink({ className }: { className?: string }) {
  return (
    <a href={useSourceCodeUrl()} className={className} target="_blank" rel="noreferrer">
      Source code
    </a>
  );
}
