import { LoaderCircle } from "lucide-react";

interface LoadingOverlayProps {
  label: string;
}

export function LoadingOverlay({ label }: LoadingOverlayProps) {
  return (
    <div role="status" aria-live="polite" className="loading-overlay absolute inset-0 z-10 flex items-center justify-center bg-background/70">
      <div className="flex max-w-[80%] items-center gap-2.5 rounded-lg border border-divider bg-card px-4 py-2.5 text-[13px] text-foreground">
        <LoaderCircle className="size-4 shrink-0 animate-spin text-muted-foreground motion-reduce:animate-none" aria-hidden="true" />
        <span className="truncate">{label}</span>
      </div>
    </div>
  );
}
