// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import Markdown from 'react-markdown';
import rehypeSanitize from 'rehype-sanitize';
import remarkGfm from 'remark-gfm';
import styles from './MarkdownPreview.module.css';

/**
 * Markdown as formatted text: GitHub's flavour, without HTML, and sanitized (ADR 0022). Links open
 * in a new tab and tell the target nothing about Flowe.
 */
export function MarkdownPreview({
  markdown,
  className,
}: {
  markdown: string;
  className?: string | undefined;
}) {
  return (
    <div className={clsx(styles.markdown, className)}>
      <Markdown
        remarkPlugins={[remarkGfm]}
        rehypePlugins={[rehypeSanitize]}
        skipHtml
        components={{
          a: ({ href, title, children }) => (
            <a href={href} title={title} target="_blank" rel="noopener noreferrer nofollow">
              {children}
            </a>
          ),
        }}
      >
        {markdown}
      </Markdown>
    </div>
  );
}
