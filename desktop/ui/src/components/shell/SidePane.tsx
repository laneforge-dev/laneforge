import type { ReactNode, Ref } from "react";
import { cn } from "@/lib/utils";

interface SidePaneProps {
  collapsed: boolean;
  narrow: boolean;
  strip?: ReactNode;
  panelRef?: Ref<HTMLDivElement>;
  className?: string;
  children: ReactNode;
}

const paneMotion = "duration-slow";
const fadeIn = cn("visible opacity-100 transition-opacity", paneMotion);
const fadeOut = cn("invisible opacity-0 transition-[opacity,visibility]", paneMotion);
const restingBackground = "bg-[color-mix(in_srgb,var(--surface)_48%,var(--bg))] [--pane-bg:color-mix(in_srgb,var(--surface)_48%,var(--bg))]";

export function SidePane({ collapsed, narrow, strip, panelRef, className, children }: SidePaneProps) {
  const overlay = narrow && !collapsed;
  const stripShown = collapsed && Boolean(strip);

  return (
    <aside
      data-collapsed={collapsed}
      className={cn(
        "relative min-h-0 transition-[width]",
        paneMotion,
        collapsed || narrow ? (strip ? "w-[var(--strip-width)]" : "w-0") : "w-[var(--tree-width)]",
        className
      )}
    >
      <div
        ref={panelRef}
        data-slot="pane-panel"
        data-overlay={overlay}
        className={cn(
          "absolute inset-y-0 left-0 overflow-hidden transition-[width,box-shadow,background-color]",
          paneMotion,
          collapsed ? (strip ? "w-[var(--strip-width)] border-r border-transparent" : "w-0") : "w-[var(--tree-width)] border-r border-divider",
          narrow && "z-30",
          overlay
            ? "bg-surface [--pane-bg:var(--surface)] shadow-[8px_0_24px_-12px_rgb(0_0_0/0.45)]"
            : cn(restingBackground, narrow && "shadow-[8px_0_24px_-12px_rgb(0_0_0/0)]")
        )}
      >
        {strip && (
          <div
            inert={!stripShown}
            aria-hidden={!stripShown || undefined}
            data-slot="pane-strip-layer"
            className={cn("absolute inset-y-0 left-0 w-[var(--strip-width)]", stripShown ? fadeIn : fadeOut)}
          >
            {strip}
          </div>
        )}
        <div
          inert={collapsed}
          aria-hidden={collapsed || undefined}
          data-slot="pane-tree-layer"
          className={cn("absolute inset-y-0 left-0 flex w-[var(--tree-width)] flex-col", collapsed ? fadeOut : fadeIn)}
        >
          {children}
        </div>
      </div>
    </aside>
  );
}
