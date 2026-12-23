import { t } from "@/i18n";

interface ChangeCountsProps {
  added: number;
  removed: number;
}

export function ChangeCounts({ added, removed }: ChangeCountsProps) {
  return (
    <span className="flex-none font-mono text-xs" aria-label={t("agent.timeline.changeCounts", { added, removed })}>
      {(added > 0 || removed === 0) && <span className="text-good">+{added}</span>}
      {added > 0 && removed > 0 && " "}
      {removed > 0 && <span className="text-muted-foreground">−{removed}</span>}
    </span>
  );
}
