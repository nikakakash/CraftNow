"use client";

import { type InputHTMLAttributes, type ReactNode, forwardRef, useState } from "react";
import { cn } from "@/lib/utils";

interface InputProps extends InputHTMLAttributes<HTMLInputElement> {
  label?: string;
  error?: string;
  icon?: ReactNode;
}

/**
 * Editorial text input. Hairline border, transparent background, minimal focus
 * ring — the focus state is handled by `:focus-visible` outlining in accent
 * color from globals.css. No inner box shadow, no rounded-10px corners from
 * the old amber-SaaS look — hairline frame, 10px corner for subtle softening.
 */
export const Input = forwardRef<HTMLInputElement, InputProps>(
  ({ label, error, icon, className, type, ...props }, ref) => {
    const [showPassword, setShowPassword] = useState(false);
    const isPassword = type === "password";

    return (
      <div className="w-full">
        {label && (
          <label
            className="block text-[12px] font-medium mb-2 font-mono uppercase tracking-[0.08em]"
            style={{ color: "var(--ink)", opacity: 0.75 }}
          >
            {label}
          </label>
        )}
        <div className="relative">
          {icon && (
            <div
              className="absolute left-3.5 top-1/2 -translate-y-1/2"
              style={{ color: "var(--muted)" }}
            >
              {icon}
            </div>
          )}
          <input
            ref={ref}
            type={isPassword && showPassword ? "text" : type}
            className={cn(
              "w-full rounded-[10px] px-4 py-2.5 text-[14px] bg-transparent transition-colors",
              "placeholder:opacity-40 focus:outline-none",
              "border-[1.5px]",
              icon ? "pl-10" : undefined,
              isPassword ? "pr-12" : undefined,
              className,
            )}
            style={{
              color: "var(--ink)",
              borderColor: error ? "#D95B5B" : "var(--line-soft)",
            }}
            onFocus={(e) => {
              if (!error) e.currentTarget.style.borderColor = "var(--accent)";
            }}
            onBlur={(e) => {
              e.currentTarget.style.borderColor = error ? "#D95B5B" : "var(--line-soft)";
            }}
            {...props}
          />
          {isPassword && (
            <button
              type="button"
              onClick={() => setShowPassword(!showPassword)}
              className="absolute right-3 top-1/2 -translate-y-1/2 transition-colors"
              style={{ color: "var(--muted)" }}
              aria-label={showPassword ? "Hide password" : "Show password"}
            >
              {showPassword ? (
                <svg xmlns="http://www.w3.org/2000/svg" className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13.875 18.825A10.05 10.05 0 0112 19c-4.478 0-8.268-2.943-9.543-7a9.97 9.97 0 011.563-3.029m5.858.908a3 3 0 114.243 4.243M9.878 9.878l4.242 4.242M9.88 9.88l-3.29-3.29m7.532 7.532l3.29 3.29M3 3l3.59 3.59m0 0A9.953 9.953 0 0112 5c4.478 0 8.268 2.943 9.543 7a10.025 10.025 0 01-4.132 5.411m0 0L21 21" />
                </svg>
              ) : (
                <svg xmlns="http://www.w3.org/2000/svg" className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M2.458 12C3.732 7.943 7.523 5 12 5c4.478 0 8.268 2.943 9.542 7-1.274 4.057-5.064 7-9.542 7-4.477 0-8.268-2.943-9.542-7z" />
                </svg>
              )}
            </button>
          )}
        </div>
        {error && (
          <p role="alert" className="text-[12px] mt-1.5" style={{ color: "#D95B5B" }}>
            {error}
          </p>
        )}
      </div>
    );
  },
);

Input.displayName = "Input";
