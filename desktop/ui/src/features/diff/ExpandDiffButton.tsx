import { Maximize2 } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Hint } from "../../components/Hint";
import { commandKeys } from "../../components/keyboard/shortcutKeys";
import { t } from "@/i18n";
import { ariaKeyShortcuts } from "@/lib/keys";
import { cn } from "@/lib/utils";

export function ExpandDiffButton({ onClick, className }: { onClick: () => void; className?: string }) {
  const keys = commandKeys("expand-diff")?.keys ?? [];
  return (
    <Hint label={t("diff.expanded.expand")} keys={keys} side="bottom">
      <Button
        type="button"
        size="icon-xs"
        variant="ghost"
        className={cn("flex-none", className)}
        aria-label={t("diff.expanded.expand")}
        aria-keyshortcuts={keys.length > 0 ? ariaKeyShortcuts(keys) : undefined}
        onClick={onClick}
      >
        <Maximize2 aria-hidden="true" />
      </Button>
    </Hint>
  );
}
