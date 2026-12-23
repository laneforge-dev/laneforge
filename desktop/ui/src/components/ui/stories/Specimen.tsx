import type { ReactNode } from "react";

export function Specimen({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="grid gap-2">
      <span className="text-[11px] font-bold tracking-[0.12em] text-muted-foreground uppercase">{label}</span>
      <div className="flex flex-wrap items-center gap-3">{children}</div>
    </div>
  );
}

export function Matrix({ children }: { children: ReactNode }) {
  return <div className="grid min-w-[560px] gap-6">{children}</div>;
}

export function ThemePair({ children }: { children: ReactNode }) {
  return (
    <div className="grid grid-cols-2 gap-0 overflow-hidden rounded-md border border-line">
      <div data-theme="light" className="bg-bg p-5 text-text">
        {children}
      </div>
      <div data-theme="dark" className="bg-bg p-5 text-text">
        {children}
      </div>
    </div>
  );
}
