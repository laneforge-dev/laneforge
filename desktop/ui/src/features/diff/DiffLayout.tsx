import type { ReactNode } from "react";

interface DiffLayoutProps {
  sidebar: ReactNode;
  children: ReactNode;
}

export function DiffLayout({ sidebar, children }: DiffLayoutProps) {
  return (
    <div className="@container/diff flex min-h-0 flex-1 flex-col">
      <div data-testid="diff-layout" className="grid min-h-0 flex-1 grid-cols-[260px_minmax(0,1fr)] @max-[960px]/diff:grid-cols-[220px_minmax(0,1fr)] @max-[720px]/diff:grid-cols-[200px_minmax(0,1fr)]">
        <aside className="m-2 mr-0 min-h-0 overflow-y-auto rounded-lg border border-divider bg-surface p-3">
          {sidebar}
        </aside>
        <section className="flex min-h-0 min-w-0 flex-col gap-4 overflow-auto p-5 @max-[960px]/diff:gap-3 @max-[960px]/diff:p-3">{children}</section>
      </div>
    </div>
  );
}
