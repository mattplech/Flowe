// SPDX-License-Identifier: AGPL-3.0-or-later

/*
 * Ordering keys (ADR 0008): short base-62 strings, compared code unit by code unit, between any two
 * of which another can always be generated. The algorithm is the one of the `fractional-indexing`
 * package, as in the server's `OrderKey`; both test suites check it against the shared vectors in
 * `tests/shared/order-keys.json`. The server decides every key; the web app computes one only to
 * show a move at once, until the server's answer replaces it (requirements §8.5).
 */

const digits = '0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz';
const smallestInteger = 'A' + '0'.repeat(26);

/** Orders keys like the server and the database (`COLLATE "C"`): code unit by code unit. */
export function compareKeys(left: string, right: string): number {
  return left < right ? -1 : left > right ? 1 : 0;
}

/**
 * A key between two others; either may be missing, for the start or the end of the order. Two
 * given the wrong way round are swapped, as the server does.
 *
 * @throws {Error} The keys are invalid or the same.
 */
export function keyBetween(first: string | null, second: string | null): string {
  if (first !== null) {
    validate(first);
  }
  if (second !== null) {
    validate(second);
  }
  if (first !== null && first === second) {
    throw new Error(`No key lies between ${first} and itself.`);
  }
  const [a, b] =
    first !== null && second !== null && first > second ? [second, first] : [first, second];
  if (a === null) {
    if (b === null) {
      return 'a0';
    }
    const integerB = integerPart(b);
    const fractionB = b.slice(integerB.length);
    if (integerB === smallestInteger) {
      return integerB + midpoint('', fractionB);
    }
    if (integerB < b) {
      return integerB;
    }
    const decremented = decrementInteger(integerB);
    if (decremented === null) {
      throw new Error(`No key comes before ${b}.`);
    }
    return decremented;
  }
  const integerA = integerPart(a);
  const fractionA = a.slice(integerA.length);
  if (b === null) {
    return incrementInteger(integerA) ?? integerA + midpoint(fractionA, null);
  }
  const integerB = integerPart(b);
  if (integerA === integerB) {
    return integerA + midpoint(fractionA, b.slice(integerB.length));
  }
  const incremented = incrementInteger(integerA);
  if (incremented === null) {
    throw new Error(`No key comes after ${a}.`);
  }
  return incremented < b ? incremented : integerA + midpoint(fractionA, null);
}

function midpoint(a: string, b: string | null): string {
  if (b !== null && a >= b) {
    throw new Error(`${a} doesn't come before ${b}.`);
  }
  if (a.endsWith('0') || b?.endsWith('0') === true) {
    throw new Error('A key’s fraction never ends in zero.');
  }
  if (b !== null) {
    let shared = 0;
    while (shared < b.length && (a[shared] ?? '0') === b[shared]) {
      shared++;
    }
    if (shared > 0) {
      return b.slice(0, shared) + midpoint(a.slice(shared), b.slice(shared));
    }
  }
  const digitA = a === '' ? 0 : digits.indexOf(a.charAt(0));
  const digitB = b === null ? digits.length : digits.indexOf(b.charAt(0));
  if (digitB - digitA > 1) {
    return digits.charAt(Math.round(0.5 * (digitA + digitB)));
  }
  return b !== null && b.length > 1
    ? b.slice(0, 1)
    : digits.charAt(digitA) + midpoint(a.slice(1), null);
}

function integerLength(head: string): number {
  if (head >= 'a' && head <= 'z') {
    return head.charCodeAt(0) - 'a'.charCodeAt(0) + 2;
  }
  if (head >= 'A' && head <= 'Z') {
    return 'Z'.charCodeAt(0) - head.charCodeAt(0) + 2;
  }
  throw new Error(`${head} can't start a key.`);
}

function integerPart(key: string): string {
  const length = integerLength(key.charAt(0));
  if (length > key.length) {
    throw new Error(`${key} is too short for its head.`);
  }
  return key.slice(0, length);
}

function validate(key: string): void {
  if (key === smallestInteger) {
    throw new Error(`${key} is reserved.`);
  }
  const integer = integerPart(key);
  if (key.slice(integer.length).endsWith('0')) {
    throw new Error(`${key} ends in zero.`);
  }
}

function incrementInteger(integer: string): string | null {
  const head = integer.charAt(0);
  const body = integer.slice(1).split('');
  let carry = true;
  for (let index = body.length - 1; carry && index >= 0; index--) {
    const digit = digits.indexOf(body[index] ?? '0') + 1;
    if (digit === digits.length) {
      body[index] = '0';
    } else {
      body[index] = digits.charAt(digit);
      carry = false;
    }
  }
  if (!carry) {
    return head + body.join('');
  }
  if (head === 'Z') {
    return 'a0';
  }
  if (head === 'z') {
    return null;
  }
  const next = String.fromCharCode(head.charCodeAt(0) + 1);
  if (next > 'a') {
    body.push('0');
  } else {
    body.pop();
  }
  return next + body.join('');
}

function decrementInteger(integer: string): string | null {
  const head = integer.charAt(0);
  const body = integer.slice(1).split('');
  let borrow = true;
  for (let index = body.length - 1; borrow && index >= 0; index--) {
    const digit = digits.indexOf(body[index] ?? '0') - 1;
    if (digit === -1) {
      body[index] = 'z';
    } else {
      body[index] = digits.charAt(digit);
      borrow = false;
    }
  }
  if (!borrow) {
    return head + body.join('');
  }
  if (head === 'a') {
    return 'Zz';
  }
  if (head === 'A') {
    return null;
  }
  const previous = String.fromCharCode(head.charCodeAt(0) - 1);
  if (previous < 'Z') {
    body.push('z');
  } else {
    body.pop();
  }
  return previous + body.join('');
}
