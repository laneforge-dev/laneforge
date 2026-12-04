import type { ReactNode } from "react";

interface EmptyStateProps {
  title: string;
  body: string;
  action?: ReactNode;
}

export function EmptyState({ title, body, action }: EmptyStateProps) {
  return (
    <div className="mx-auto my-12 grid max-w-[460px] justify-items-center gap-2 px-6 text-center">
      <h2 className="text-sm">{title}</h2>
      <p className="text-muted-foreground">{body}</p>
      {action}
    </div>
  );
}
