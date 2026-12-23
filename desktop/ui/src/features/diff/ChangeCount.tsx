import { t } from "@/i18n";
import { cn } from "@/lib/utils";

interface ChangeCountProps {
  additions: number;
  deletions: number;
  className?: string;
}

export function ChangeCount({ additions, deletions, className }: ChangeCountProps) {
  if (additions === 0 && deletions === 0) {
    return null;
  }

  return (
    <span className={cn("inline-flex flex-none gap-1.5 font-mono text-[11px] tabular-nums", className)}>
      {additions > 0 && <span className="text-good">{t("diff.additions", { count: additions })}</span>}
      {deletions > 0 && <span className="text-muted-foreground">{t("diff.deletions", { count: deletions })}</span>}
    </span>
  );
}
