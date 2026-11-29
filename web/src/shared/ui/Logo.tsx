// SPDX-License-Identifier: AGPL-3.0-or-later

import logoUrl from './logo.svg';
import styles from './Logo.module.css';

/**
 * The Flowe logo and the name beside it. The logo is an image file rather than inline SVG, so its
 * gradient and filter IDs can't clash with other SVGs on the page. Its alternative text is empty:
 * the name beside it is read instead.
 */
export function Logo() {
  return (
    <span className={styles.logo}>
      <img className={styles.mark} src={logoUrl} width={32} height={32} alt="" />
      <span className={styles.name}>Flowe</span>
    </span>
  );
}
