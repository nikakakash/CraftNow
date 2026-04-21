"use client";

import { type ButtonHTMLAttributes, type ReactNode } from "react";
import { cn } from "@/lib/utils";
import { Spinner } from "./Spinner";

/**
 * Editorial button. Three primary variants map to the HTML reference's
 * .btn-primary / .btn-secondary / .btn-ghost. Legacy variants ("accent",
 * "danger") are kept as aliases pointing at sensible replacements so older
 * call sites don't break — phase them out gradually:
 *   accent → primary (reads the same: dark button that hovers to terracotta)
 *   danger → secondary + custom className if you want red
 */
type Variant = "primary" | "secondary" | "ghost" | "accent" | "danger";
type Size = "sm" | "md" | "lg";

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variant;
  size?: Size;
  loading?: boolean;
  children: ReactNode;
}

// Maps the legacy alias variants onto the three real ones so the DOM always
// receives a single known btn-* class. Keeps CSS simple; easy to drop later.
const variantClass: Record<Variant, string> = {
  primary: "btn-primary",
  secondary: "btn-secondary",
  ghost: "btn-ghost",
  accent: "btn-primary", // alias — same visual behaviour
  danger: "btn-secondary", // alias — was a red ghost; callers should use className for color
};

// Sizes override .btn's default padding/font-size from globals.css
const sizeClass: Record<Size, string> = {
  sm: "px-4 py-2 text-[12px]",
  md: "", // default from .btn — 14px 22px padding, 14px font
  lg: "px-7 py-4 text-[15px]",
};

export function Button({
  variant = "primary",
  size = "md",
  loading = false,
  disabled,
  children,
  className,
  ...props
}: ButtonProps) {
  return (
    <button
      disabled={disabled || loading}
      className={cn(
        "btn",
        variantClass[variant],
        sizeClass[size],
        className,
      )}
      {...props}
    >
      {loading && <Spinner size="sm" />}
      {children}
    </button>
  );
}
