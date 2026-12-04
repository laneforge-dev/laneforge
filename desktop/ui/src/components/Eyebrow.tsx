import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

interface EyebrowProps {
  className?: string;
  children: ReactNode;
}

export function Eyebrow({ className, children }: EyebrowProps) {
  return (
    <span className={cn("inline-block text-[11px] font-bold tracking-[.12em] text-brand-ink uppercase", className)}>{children}</span>
  );
}
