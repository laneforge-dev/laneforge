import type { LucideIcon } from "lucide-react";
import { Button } from "@/components/ui/button";
import { AnimatedValue, useInSlidingIndicatorScope } from "@/components/motion";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { Hint } from "../Hint";
import type { KeyBinding } from "../keyboard/shortcutKeys";
import { shellItemClass } from "./shellItem";

interface RailLinkProps {
  label: string;
  text?: string;
  icon: LucideIcon;
  active?: boolean;
  containsActive?: boolean;
  count?: number;
  countHint?: string;
  shortcut?: KeyBinding;
  onSelect: () => void;
}

export function RailLink({ label, text = label, icon: Icon, active = false, containsActive = false, count = 0, countHint, shortcut, onSelect }: RailLinkProps) {
  const current = active || containsActive;
  const sliding = useInSlidingIndicatorScope();
  return (
    <Hint
      label={count > 0 && countHint ? t("rail.hintWithCount", { name: label, count: countHint }) : label}
      keys={shortcut?.keys}
      sequence={shortcut?.sequence}
      side="right"
    >
      <Button
        type="button"
        variant="ghost"
        data-sidebar-row=""
        data-sidebar-item=""
        aria-label={text === label ? undefined : label}
        aria-current={active ? "page" : containsActive ? "true" : undefined}
        onClick={onSelect}
        className={cn(
          shellItemClass,
          "min-h-9 gap-2.5 rounded-lg px-[9px] text-[13px]",
          "max-[720px]:size-11 max-[720px]:justify-center max-[720px]:p-0",
          "whitespace-nowrap",
          current && "text-text",
          current && !sliding &&
            "bg-raised before:absolute before:-left-2.5 before:h-[18px] before:w-[3px] before:rounded-r-[3px] before:bg-brand max-[720px]:before:-left-1.5 group-data-[collapsed=true]/rail:before:-left-[9.5px]"
        )}
      >
        <Icon className="size-[18px] flex-none" strokeWidth={1.8} aria-hidden="true" />
        {count > 0 && (
          <span
            aria-hidden="true"
            data-slot="rail-count-dot"
            className="pointer-events-none absolute top-1.5 left-[22px] hidden size-2 rounded-full bg-text ring-2 ring-[color-mix(in_srgb,var(--surface)_72%,var(--bg))] group-data-[collapsed=true]/rail:block max-[720px]:block max-[720px]:left-auto max-[720px]:right-2"
          />
        )}
        <span className="min-w-0 overflow-hidden transition-opacity duration-base max-[720px]:sr-only group-data-[collapsed=true]/rail:opacity-0">{text}</span>
        {count > 0 && (
          <span className="ml-auto text-[11px] font-bold text-text tabular-nums transition-opacity duration-base max-[720px]:sr-only group-data-[collapsed=true]/rail:opacity-0">
            <AnimatedValue value={count}>{count}</AnimatedValue>
            <span className="sr-only"> {t("rail.waiting", { count })}</span>
          </span>
        )}
      </Button>
    </Hint>
  );
}
