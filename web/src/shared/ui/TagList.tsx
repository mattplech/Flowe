// SPDX-License-Identifier: AGPL-3.0-or-later

import { useLayoutEffect, useRef, useState } from 'react';
import { visibleTagCount } from './fitTags';
import { Tag, type TagData } from './Tag';
import styles from './TagList.module.css';
import { VisuallyHidden } from './VisuallyHidden';

/**
 * Tags in one line. As many as fit are shown, in order; the rest collapse into a "+N" chip that
 * names them for screen readers and on hover. Whenever the line's width changes, the tags are
 * fitted again.
 *
 * Every tag is also drawn once, invisibly, in a measuring line that never wraps or shrinks: its
 * widths decide how many of the visible tags fit.
 */
export function TagList({ tags }: { tags: readonly TagData[] }) {
  const lineRef = useRef<HTMLUListElement>(null);
  const measureRef = useRef<HTMLDivElement>(null);
  const [shown, setShown] = useState(tags.length);

  useLayoutEffect(() => {
    const line = lineRef.current;
    const measure = measureRef.current;
    if (line === null || measure === null) {
      return;
    }

    const fit = () => {
      const chips = [...measure.children].map((chip) => chip.getBoundingClientRect().width);
      const moreWidth = chips.pop() ?? 0;
      const gap = Number.parseFloat(getComputedStyle(line).columnGap) || 0;
      setShown(
        visibleTagCount({
          tagWidths: chips,
          moreWidth,
          gap,
          available: line.getBoundingClientRect().width,
        }),
      );
    };

    fit();
    // The line changes width with the card; the measuring line, when the font finishes loading.
    const observer = new ResizeObserver(fit);
    observer.observe(line);
    observer.observe(measure);
    return () => {
      observer.disconnect();
    };
  }, [tags]);

  if (tags.length === 0) {
    return null;
  }

  const visible = tags.slice(0, shown);
  const hidden = tags.slice(shown);
  const hiddenNames = hidden.map((tag) => tag.name).join(', ');

  return (
    <div className={styles.tags}>
      <ul ref={lineRef} className={styles.line} aria-label="Tags">
        {visible.map((tag) => (
          <li key={tag.id} className={styles.item}>
            <Tag name={tag.name} color={tag.color} isDeleted={tag.isDeleted} />
          </li>
        ))}
        {hidden.length > 0 && (
          <li className={styles.more} title={hiddenNames}>
            {/* Screen readers read the sentence instead of the bare count. */}
            <span aria-hidden="true">
              <Tag name={`+${String(hidden.length)}`} color="slate" />
            </span>
            <VisuallyHidden>{`${String(hidden.length)} more: ${hiddenNames}`}</VisuallyHidden>
          </li>
        )}
      </ul>
      <div ref={measureRef} className={styles.measure} aria-hidden="true">
        {tags.map((tag) => (
          <Tag key={tag.id} name={tag.name} color={tag.color} isDeleted={tag.isDeleted} />
        ))}
        <Tag name={`+${String(tags.length)}`} color="slate" />
      </div>
    </div>
  );
}
