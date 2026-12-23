import type { ReactNode } from "react";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";

export function ProgressStripe({ className }: { className?: string }) {
  return (
    <div data-slot="progress-stripe" aria-hidden="true" className={cn("h-[2px] w-full overflow-hidden bg-raised", className)}>
      <div className="h-full w-1/4 rounded-full bg-text/60 animate-indeterminate motion-reduce:animate-none" />
    </div>
  );
}

const listWidths = [72, 58, 64, 46, 52];

export function ShellSkeleton({ busy = false, dimmed = false, children }: { busy?: boolean; dimmed?: boolean; children?: ReactNode }) {
  return (
    <div className="relative flex h-full bg-bg text-text">
      <div aria-hidden="true" className={cn("contents", dimmed && "[&>*]:opacity-50")}>
        <div className="flex w-[var(--rail-width)] flex-none flex-col gap-2 border-r border-divider bg-[color-mix(in_srgb,var(--surface)_72%,var(--bg))] px-2.5 py-3.5 max-[720px]:w-[var(--rail-width-compact)]">
          {[0, 1, 2, 3].map((index) => (
            <Skeleton key={index} className="h-7" />
          ))}
          <Skeleton className="mt-auto h-7" />
        </div>
        <div className="flex min-w-0 flex-1 flex-col">
          <div className="relative flex h-[var(--page-header-height)] flex-none items-center gap-3 border-b border-divider px-4">
            <Skeleton className="h-3.5 w-24" />
            <Skeleton className="ml-auto h-7 w-20" />
            {busy && <ProgressStripe className="absolute inset-x-0 -bottom-px bg-transparent" />}
          </div>
          <div className="grid content-start gap-2 px-6 py-5">
            <Skeleton className="mb-2 h-3 w-28" />
            {listWidths.map((width) => (
              <div key={width} className="flex h-10 items-center gap-3">
                <Skeleton className="size-2.5 rounded-full" />
                <Skeleton className="h-3" style={{ width: `${width}%` }} />
              </div>
            ))}
          </div>
        </div>
      </div>
      {children}
    </div>
  );
}

export function StatusCard({ children, role }: { children: ReactNode; role?: "status" | "alert" }) {
  return (
    <div className="absolute inset-0 grid place-items-center p-6">
      <div
        role={role}
        aria-live={role ? "polite" : undefined}
        className="grid w-[340px] max-w-full gap-3 rounded-lg bg-surface p-4 shadow-overlay"
      >
        {children}
      </div>
    </div>
  );
}

export function formatElapsed(ms: number): string {
  const total = Math.max(0, Math.floor(ms / 1000));
  return `${Math.floor(total / 60)}:${String(total % 60).padStart(2, "0")}`;
}
