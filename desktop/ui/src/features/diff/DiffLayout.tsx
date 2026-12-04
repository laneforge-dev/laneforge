import type { ReactNode } from "react";

interface DiffLayoutProps {
  sidebar: ReactNode;
  children: ReactNode;
}

export function DiffLayout({ sidebar, children }: DiffLayoutProps) {
  return (
    <div className="grid min-h-0 flex-1 grid-cols-[260px_minmax(0,1fr)] max-[780px]:grid-cols-1 max-[780px]:grid-rows-[auto_minmax(0,1fr)]">
      <aside className="min-h-0 overflow-y-auto border-r border-line bg-surface p-4 max-[780px]:max-h-[40vh] max-[780px]:border-r-0 max-[780px]:border-b">
        {sidebar}
      </aside>
      <section className="flex min-h-0 min-w-0 flex-col gap-4 overflow-auto p-5">{children}</section>
    </div>
  );
}
