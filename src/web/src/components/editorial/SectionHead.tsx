'use client';

import type { ReactNode } from 'react';
import { Kicker } from './Kicker';

interface SectionHeadProps {
  /** Small mono uppercase label above the title, e.g. "01 — Services". */
  kicker: ReactNode;
  /** Main title text before the italic accent word. */
  title: ReactNode;
  /** Italic accent word/phrase appended to the title in accent color. */
  em?: ReactNode;
  /** Optional right-aligned slot — typically a "See all" link or prev/next buttons. */
  right?: ReactNode;
}

/**
 * Standard section heading per the editorial reference: kicker above a giant
 * serif title. The last word is italicized and tinted accent. Right-aligned
 * slot is the usual place for secondary actions.
 * Title size responds to the viewport via clamp() — bigger on wide screens.
 */
export function SectionHead({ kicker, title, em, right }: SectionHeadProps) {
  return (
    <div className="flex flex-col md:flex-row md:items-end justify-between gap-4 md:gap-10 mb-8 md:mb-12">
      <div>
        <Kicker className="mb-5">{kicker}</Kicker>
        <h2
          className="serif m-0 font-normal max-w-[900px]"
          style={{
            fontSize: 'clamp(36px, 6vw, 88px)',
            lineHeight: 0.95,
            letterSpacing: '-0.02em',
          }}
        >
          {title}
          {em && (
            <>
              {' '}
              <em className="not-italic sm:italic" style={{ color: 'var(--accent)', fontStyle: 'italic' }}>
                {em}
              </em>
            </>
          )}
        </h2>
      </div>
      {right}
    </div>
  );
}
