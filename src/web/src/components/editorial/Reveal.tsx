'use client';

import { useEffect, useRef, useState, type CSSProperties, type ElementType, type ReactNode } from 'react';
import { cn } from '@/lib/utils';

interface RevealProps {
  children: ReactNode;
  delay?: number;
  as?: ElementType;
  className?: string;
  style?: CSSProperties;
}

/**
 * Fade-up-on-scroll wrapper. IntersectionObserver fires once, sets `.in`, and
 * the CSS transition in globals.css does the rest. `delay` (ms) staggers
 * siblings in a row or grid — typically 40-80ms between items.
 */
export function Reveal({ children, delay = 0, as: As = 'div', className, style }: RevealProps) {
  const ref = useRef<HTMLElement | null>(null);
  const [show, setShow] = useState(false);

  useEffect(() => {
    const el = ref.current;
    if (!el) return;
    const obs = new IntersectionObserver(
      ([entry]) => {
        if (entry.isIntersecting) {
          setShow(true);
          obs.disconnect();
        }
      },
      { threshold: 0.08 },
    );
    obs.observe(el);
    return () => obs.disconnect();
  }, []);

  const Component = As as ElementType;
  return (
    <Component
      ref={ref as React.Ref<HTMLElement>}
      className={cn('reveal', show && 'in', className)}
      style={{ transitionDelay: `${delay}ms`, ...style }}
    >
      {children}
    </Component>
  );
}
