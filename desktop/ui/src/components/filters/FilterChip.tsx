import { X } from "lucide-react";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";

interface FilterChipProps {
  label: string;
  onRemove: () => void;
  className?: string;
}

export function FilterChip({ label, onRemove, className }: FilterChipProps) {
  return (
    <Button
      type="button"
      variant="ghost"
      size="xs"
      data-slot="filter-chip"
      aria-label={t("radar.filter.remove", { filter: label })}
      className={cn("group/filter-chip h-6 min-h-6 max-w-full min-w-0 gap-1.5 rounded-md bg-raised/60 px-2 text-xs font-normal text-text hover:bg-raised hover:text-text", className)}
      onClick={onRemove}
    >
      <span className="min-w-0 truncate">{label}</span>
      <X aria-hidden="true" className="text-muted-foreground group-hover/filter-chip:text-text" />
    </Button>
  );
}
