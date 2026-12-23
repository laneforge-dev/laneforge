import { Button } from "@/components/ui/button";
import { numberFormat, t } from "@/i18n";
import type { LineLimit } from "./LineLimit";
import { MAX_LINES } from "./useLineLimit";

interface LineLimitFooterProps {
  limit: LineLimit;
  total: number;
}

export function LineLimitFooter({ limit, total }: LineLimitFooterProps) {
  if (limit.canExpand) {
    return (
      <Button
        variant="ghost"
        size="xs"
        onClick={limit.expand}
        className="mt-1 min-h-0 rounded-md border-0 px-1.5 py-0.5 text-xs font-normal text-muted-foreground hover:bg-raised hover:text-text hover:shadow-none"
      >
        {t("agent.timeline.lines.showAll", { total: numberFormat().format(total) })}
      </Button>
    );
  }

  if (limit.tooLarge) {
    return (
      <p className="mt-1 text-xs text-muted-foreground">
        {t("agent.timeline.lines.tooLarge", { total: numberFormat().format(total), max: numberFormat().format(MAX_LINES) })}
      </p>
    );
  }

  return null;
}
