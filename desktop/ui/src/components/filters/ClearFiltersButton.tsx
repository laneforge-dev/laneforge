import { Button } from "@/components/ui/button";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";

interface ClearFiltersButtonProps {
  count: number;
  onClear: () => void;
  className?: string;
}

export function ClearFiltersButton({ count, onClear, className }: ClearFiltersButtonProps) {
  const active = count > 0;
  return (
    <Tooltip>
      <TooltipTrigger asChild>
        <Button
          size="sm"
          variant="ghost"
          aria-disabled={!active || undefined}
          onClick={() => {
            if (active) {
              onClear();
            }
          }}
          className={cn("aria-disabled:cursor-default aria-disabled:opacity-50 aria-disabled:hover:text-muted-foreground aria-disabled:hover:shadow-none aria-disabled:active:translate-y-0", className)}
        >
          {t("filters.clearAll")}
        </Button>
      </TooltipTrigger>
      <TooltipContent>{active ? t("filters.clearCount", { count }) : t("filters.noneSet")}</TooltipContent>
    </Tooltip>
  );
}
