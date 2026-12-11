import type { ReactNode } from "react";

interface EmptyStateProps {
  title: string;
  body: string;
  action?: ReactNode;
}

export function EmptyState({ title, body, action }: EmptyStateProps) {
  return (
    <div className="m-auto grid max-w-[560px] justify-items-center gap-2 px-6 py-12 text-center">
      <h2 className="text-sm">{title}</h2>
      <p className="text-balance text-muted-foreground">{body}</p>
      {action && <div className="mt-2">{action}</div>}
    </div>
  );
}
