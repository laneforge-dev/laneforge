import { useRef, type ComponentProps } from "react";
import { CircleCheck, CircleX, Info, TriangleAlert, type LucideIcon } from "lucide-react";
import { useEnterOnChange } from "@/lib/motion";
import { cn } from "@/lib/utils";

export type StatusTone = "success" | "error" | "warning" | "info";

const toneIcons: Record<StatusTone, LucideIcon> = {
  success: CircleCheck,
  error: CircleX,
  warning: TriangleAlert,
  info: Info
};

const statusToneColors: Record<StatusTone, string> = {
  success: "text-good",
  error: "text-destructive",
  warning: "text-caution",
  info: "text-info"
};

type StatusIconProps = Omit<ComponentProps<LucideIcon>, "ref"> & {
  tone: StatusTone;
  icon?: LucideIcon;
};

export function StatusIcon({ tone, icon, className, ...props }: StatusIconProps) {
  const Icon = icon ?? toneIcons[tone];
  const element = useRef<SVGSVGElement>(null);
  useEnterOnChange(element, `${tone}:${Icon.displayName ?? ""}`, "fade");
  const labelled = props["aria-label"] !== undefined || props["aria-labelledby"] !== undefined;
  return <Icon ref={element} aria-hidden={labelled ? undefined : true} data-tone={tone} {...props} className={cn("size-3.5 flex-none", statusToneColors[tone], className)} />;
}
