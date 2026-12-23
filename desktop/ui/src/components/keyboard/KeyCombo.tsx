import { Kbd } from "@/components/ui/kbd";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";

interface KeyComboProps {
  keys: string[];
  sequence?: boolean;
  className?: string;
}

export function KeyCombo({ keys, sequence = false, className }: KeyComboProps) {
  if (sequence) {
    return (
      <span className={cn("flex items-center gap-1 text-[11px] text-muted-foreground", className)}>
        {keys.map((key, index) => (
          <span key={`${key}-${index}`} className="flex items-center gap-1">
            {index > 0 && t("shortcuts.then")}
            <Kbd className="min-w-5">{key}</Kbd>
          </span>
        ))}
      </span>
    );
  }

  return (
    <span className={cn("flex items-center gap-0.5", className)}>
      {keys.map((key, index) => (
        <Kbd key={`${key}-${index}`} className="min-w-5">
          {key}
        </Kbd>
      ))}
    </span>
  );
}
