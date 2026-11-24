// SPDX-License-Identifier: AGPL-3.0-or-later

import type { ZxcvbnFactory } from '@zxcvbn-ts/core';

export interface PasswordStrength {
  /** zxcvbn's score, from 0 (very easy to guess) to 4. */
  score: 0 | 1 | 2 | 3 | 4;
  /** The score the server requires. */
  minScore: number;
  tooWeak: boolean;
  /** What makes the password weak, when zxcvbn can say. */
  warning?: string;
  /** How to make it stronger. */
  suggestions: string[];
}

let estimator: Promise<ZxcvbnFactory> | undefined;

/**
 * zxcvbn with its English and common dictionaries. They weigh several hundred kilobytes, so they
 * load only once a page asks for an estimate, and only once per visit.
 */
function loadEstimator(): Promise<ZxcvbnFactory> {
  estimator ??= Promise.all([
    import('@zxcvbn-ts/core'),
    import('@zxcvbn-ts/language-common'),
    import('@zxcvbn-ts/language-en'),
  ]).then(
    ([core, common, english]) =>
      new core.ZxcvbnFactory({
        dictionary: { ...common.dictionary, ...english.dictionary },
        graphs: common.adjacencyGraphs,
        translations: english.translations,
      }),
  );
  return estimator;
}

/**
 * The words tied to the account, one by one, the way the server passes them: zxcvbn finds "Jana"
 * in a password but not the phrase "Jana Nováková". "Flowe" itself always counts.
 */
function wordsOf(userInputs: readonly string[]): string[] {
  const words = userInputs.flatMap((input) => input.split(/\s+/)).filter((word) => word !== '');
  return [...new Set([...words.map((word) => word.toLowerCase()), 'flowe'])];
}

/**
 * Estimates how easy a password is to guess (requirements §6.1), so the form can say so while it
 * is typed. `minScore` is the server's threshold, from the system status (ADR 0036). The server
 * makes the same check when the form is sent, and has the final word.
 */
export async function estimatePasswordStrength(
  password: string,
  userInputs: readonly string[],
  minScore: number,
): Promise<PasswordStrength> {
  const zxcvbn = await loadEstimator();
  const { score, feedback } = zxcvbn.check(password, wordsOf(userInputs));
  return {
    score,
    minScore,
    tooWeak: score < minScore,
    ...(feedback.warning === null || feedback.warning === '' ? {} : { warning: feedback.warning }),
    suggestions: feedback.suggestions,
  };
}
