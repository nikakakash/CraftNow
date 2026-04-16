"use client";

import { type TextareaHTMLAttributes, forwardRef } from "react";
import { cn } from "@/lib/utils";

interface TextareaProps extends TextareaHTMLAttributes<HTMLTextAreaElement> {
  label?: string;
  error?: string;
}

export const Textarea = forwardRef<HTMLTextAreaElement, TextareaProps>(
  ({ label, error, className, ...props }, ref) => {
    return (
      <div className="w-full">
        {label && (
          <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-1.5">{label}</label>
        )}
        <textarea
          ref={ref}
          className={cn(
            "w-full bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-[10px] px-4 py-2.5 text-stone-900 dark:text-stone-100 placeholder:text-stone-400 dark:placeholder:text-stone-500",
            "focus:outline-none focus:ring-[3px] focus:ring-amber-500/15 dark:focus:ring-amber-500/25 focus:border-amber-500 transition-all duration-200",
            "min-h-[100px] resize-y",
            error && "border-red-500 focus:ring-red-500/15 focus:border-red-500",
            className
          )}
          {...props}
        />
        {error && <p className="text-red-600 dark:text-red-400 text-sm mt-1">{error}</p>}
      </div>
    );
  }
);

Textarea.displayName = "Textarea";
