import { Button } from "@/components/ui/button";

interface BulkBarProps {
  count: number;
  canStop: boolean;
  canArchive: boolean;
  onClear: () => void;
  onStop: () => void;
  onArchive: () => void;
}

export function BulkBar({ count, canStop, canArchive, onClear, onStop, onArchive }: BulkBarProps) {
  return (
    <div
      role="region"
      aria-label="Selected sessions"
      className="sticky bottom-4 mx-auto mt-4 flex w-max items-center gap-2 rounded-[var(--r-md)] border border-line-strong bg-raised py-2 pr-2 pl-4 shadow-overlay"
    >
      <strong>{count} selected</strong>
      <Button variant="ghost" onClick={onClear}>
        Clear
      </Button>
      <Button disabled={!canStop} onClick={onStop}>
        Stop
      </Button>
      <Button disabled={!canArchive} onClick={onArchive}>
        Archive
      </Button>
    </div>
  );
}
