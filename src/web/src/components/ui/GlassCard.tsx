"use client";

import { type ReactNode } from "react";
import { cn } from "@/lib/utils";

interface GlassCardProps {
  children: ReactNode;
  className?: string;
  hover?: boolean;
  animated?: boolean;
  onClick?: () => void;
}

/**
 * Former frosted-glass card, now a hairline Panel per the editorial redesign.
 * Paper background, 1px ink-soft border, 14px radius, no shadow. The name is
 * kept (`GlassCard`) to avoid rippling imports across dozens of call sites —
 * the aesthetic changed but the JSX API is identical.
 */
export function GlassCard({
  children,
  className,
  hover = true,
  animated = false,
  onClick,
}: GlassCardProps) {
  return (
    <div
      onClick={onClick}
      className={cn(
        "rounded-[14px] border border-[var(--line-soft)] bg-[var(--paper)]",
        hover && "transition-colors duration-200 hover:bg-[var(--paper-warm)]",
        animated && "animate-fade-in",
        onClick && "cursor-pointer",
        className,
      )}
    >
      {children}
    </div>
  );
}
