// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useId, useLayoutEffect, useRef, useState, type ReactNode } from 'react';
import { prefersReducedMotion } from '../../shared/lib';
import { ChevronLeftIcon, ChevronRightIcon, IconButton } from '../../shared/ui';
import styles from './HomeView.module.css';

interface Overflow {
  back: boolean;
  forward: boolean;
}

/**
 * A home page section whose cards sit in one row that scrolls sideways when they don't all fit.
 * Three things show that it scrolls:
 *
 * - arrow buttons beside the heading, on devices with a mouse, each moving the row by one card
 *   and disabled at its end; they are hidden while every card fits;
 * - the row fades out on each side where more cards are hidden;
 * - the scroll bar.
 *
 * Touch, trackpad, Shift and the mouse wheel, and moving the keyboard focus to a card scroll it
 * too. Cards snap to the start of the row.
 */
export function CardRow({
  icon,
  title,
  meta,
  children,
}: {
  icon: ReactNode;
  title: string;
  meta: string;
  /** The cards, each in a {@link CardRowItem}. */
  children: ReactNode;
}) {
  const headingId = useId();
  const scrollerRef = useRef<HTMLDivElement>(null);
  const [overflow, setOverflow] = useState<Overflow>({ back: false, forward: false });

  useLayoutEffect(() => {
    const scroller = scrollerRef.current;
    if (scroller === null) {
      return;
    }

    // One pixel of tolerance: browsers round scroll positions on zoomed or high-density screens.
    const update = () => {
      const back = scroller.scrollLeft > 1;
      const forward = scroller.scrollLeft + scroller.clientWidth < scroller.scrollWidth - 1;
      setOverflow((current) =>
        current.back === back && current.forward === forward ? current : { back, forward },
      );
    };

    update();
    scroller.addEventListener('scroll', update, { passive: true });
    const observer = new ResizeObserver(update);
    observer.observe(scroller);
    if (scroller.firstElementChild !== null) {
      observer.observe(scroller.firstElementChild);
    }
    return () => {
      scroller.removeEventListener('scroll', update);
      observer.disconnect();
    };
  }, []);

  /** Moves the row by one card; snapping then lines the next card up with the page. */
  const scrollByCard = (direction: 1 | -1) => {
    const scroller = scrollerRef.current;
    const card = scroller?.querySelector('li');
    if (scroller === null || card === null || card === undefined) {
      return;
    }
    const gap = Number.parseFloat(getComputedStyle(card.parentElement ?? card).columnGap) || 0;
    const reduceMotion = prefersReducedMotion();
    scroller.scrollBy({
      left: direction * (card.getBoundingClientRect().width + gap),
      behavior: reduceMotion ? 'instant' : 'smooth',
    });
  };

  const scrolls = overflow.back || overflow.forward;

  return (
    <section className={styles.section} aria-labelledby={headingId}>
      <div className={styles.rowHeading}>
        <span className={styles.rowIcon}>{icon}</span>
        <h2 id={headingId} className={styles.rowTitle}>
          {title}
        </h2>
        <p className={styles.rowMeta}>{meta}</p>
        {scrolls && (
          <div className={styles.rowArrows}>
            <IconButton
              aria-label={`Scroll ${title} back`}
              size="medium"
              className={styles.rowArrow}
              isDisabled={!overflow.back}
              onPress={() => {
                scrollByCard(-1);
              }}
            >
              <ChevronLeftIcon size={18} />
            </IconButton>
            <IconButton
              aria-label={`Scroll ${title} forward`}
              size="medium"
              className={styles.rowArrow}
              isDisabled={!overflow.forward}
              onPress={() => {
                scrollByCard(1);
              }}
            >
              <ChevronRightIcon size={18} />
            </IconButton>
          </div>
        )}
      </div>
      <div
        ref={scrollerRef}
        className={clsx(
          styles.scroller,
          overflow.back && styles.fadeStart,
          overflow.forward && styles.fadeEnd,
        )}
      >
        <ul className={styles.row}>{children}</ul>
      </div>
    </section>
  );
}

export function CardRowItem({ children }: { children: ReactNode }) {
  return <li className={styles.rowItem}>{children}</li>;
}
