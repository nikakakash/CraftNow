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
        "bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-700/60 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none",
        hover && "transition-all duration-200 hover:shadow-md dark:hover:shadow-stone-900/50 hover:-translate-y-[1px]",
        animated && "animate-fade-in",
        onClick && "cursor-pointer",
        className
      )}
    >
      {children}
    </div>
  );
}
