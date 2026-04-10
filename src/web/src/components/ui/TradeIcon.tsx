import { cn } from "@/lib/utils";
import { TRADE_ICONS } from "@/lib/constants";
import type { TradeType } from "@/lib/types";

type Size = "sm" | "md" | "lg";

interface TradeIconProps {
  trade: TradeType;
  size?: Size;
}

const sizeClasses: Record<Size, string> = {
  sm: "w-8 h-8 text-base",
  md: "w-10 h-10 text-xl",
  lg: "w-14 h-14 text-2xl",
};

export function TradeIcon({ trade, size = "md" }: TradeIconProps) {
  return (
    <span
      className={cn(
        "inline-flex items-center justify-center rounded-full glass",
        sizeClasses[size]
      )}
    >
      {TRADE_ICONS[trade]}
    </span>
  );
}
