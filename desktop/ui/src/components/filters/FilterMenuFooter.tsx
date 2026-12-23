import { DropdownMenuItem, DropdownMenuSeparator } from "@/components/ui/dropdown-menu";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";

interface FilterMenuFooterProps {
  active: boolean;
  onClear: () => void;
  label?: string;
  className?: string;
}

export function FilterMenuFooter({ active, onClear, label, className }: FilterMenuFooterProps) {
  return (
    <>
      <DropdownMenuSeparator />
      <DropdownMenuItem disabled={!active} onSelect={onClear} className={cn("text-muted-foreground", className)}>
        {label ?? t("filters.clear")}
      </DropdownMenuItem>
    </>
  );
}
