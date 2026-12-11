import type { ReactNode } from "react";
import { ThemeToggle } from "./ThemeToggle";

interface TopbarProps {
  title: ReactNode;
  subtitle?: ReactNode;
  children?: ReactNode;
  showThemeToggle?: boolean;
}

export function Topbar({ title, subtitle, children, showThemeToggle = true }: TopbarProps) {
  return (
    <header
      data-tauri-drag-region
      className="sticky top-0 z-20 flex min-h-[var(--topbar-height)] flex-none items-center gap-4 border-b border-line bg-[color-mix(in_srgb,var(--bg)_94%,transparent)] px-6 py-3 backdrop-blur-[14px] max-[720px]:flex-wrap max-[720px]:items-start max-[720px]:gap-x-3 max-[720px]:gap-y-2 max-[720px]:px-3.5"
    >
      <div className="mr-auto min-w-0" data-tauri-drag-region>
        <h2 className="truncate">{title}</h2>
        {subtitle && <p className="truncate text-muted-foreground max-[720px]:hidden">{subtitle}</p>}
      </div>
      {children && <div className="flex flex-none items-center gap-2 max-[720px]:flex-wrap">{children}</div>}
      {showThemeToggle && <ThemeToggle />}
    </header>
  );
}
