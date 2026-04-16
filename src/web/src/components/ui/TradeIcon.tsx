import { cn } from "@/lib/utils";
import { TRADE_ICON_COLORS } from "@/lib/constants";
import { Droplets, Zap, Hammer, Pipette, Wrench, Thermometer, Paintbrush } from "lucide-react";
import { TradeType } from "@/lib/types";

type Size = "sm" | "md" | "lg";

interface TradeIconProps {
  trade: TradeType;
  size?: Size;
}

const sizeClasses: Record<Size, { container: string; icon: number }> = {
  sm: { container: "w-8 h-8", icon: 16 },
  md: { container: "w-10 h-10", icon: 20 },
  lg: { container: "w-14 h-14", icon: 28 },
};

const TRADE_LUCIDE_ICONS: Record<TradeType, React.ComponentType<{ size?: number; className?: string }>> = {
  [TradeType.Plumber]: Droplets,
  [TradeType.Electrician]: Zap,
  [TradeType.Carpenter]: Hammer,
  [TradeType.DrainCleaning]: Pipette,
  [TradeType.Handyman]: Wrench,
  [TradeType.HVAC]: Thermometer,
  [TradeType.Finisher]: Paintbrush,
};

export function TradeIcon({ trade, size = "md" }: TradeIconProps) {
  const Icon = TRADE_LUCIDE_ICONS[trade];
  const colors = TRADE_ICON_COLORS[trade];
  const s = sizeClasses[size];

  return (
    <span
      className={cn(
        "inline-flex items-center justify-center rounded-[10px]",
        s.container,
        colors.bg
      )}
    >
      <Icon size={s.icon} className={colors.stroke} />
    </span>
  );
}
