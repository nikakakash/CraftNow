import { cn } from "@/lib/utils";

type Size = "sm" | "md" | "lg";

interface SpinnerProps {
  size?: Size;
}

const sizeClasses: Record<Size, string> = {
  sm: "w-4 h-4",
  md: "w-6 h-6",
  lg: "w-10 h-10",
};

export function Spinner({ size = "md" }: SpinnerProps) {
  return (
    <div
      className={cn(
        "animate-spin rounded-full border-2 border-amber-500 border-t-transparent",
        sizeClasses[size]
      )}
    />
  );
}
