import { Gauge } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { commandKeys } from "../keyboard/shortcutKeys";
import { Hint } from "../Hint";
import { LimitsPanel } from "../usageLimits/LimitsPanel";
import { useClock } from "../usageLimits/useClock";
import { effectiveSnapshot, isWindowCurrent, nextResetAt } from "../../domain/usageLimits/effectiveUsageLimits";
import { compactWindows, severityFor, severityTextClass, tightestWindow, usedPercent } from "../../domain/usageLimits/usageLimitFormat";
import { useUsageLimits } from "../../domain/usageLimits/usageLimitsStore";
import { useStore } from "../../state/createStore";
import { limitsPanelStore, setLimitsPanelOpen } from "../../state/limitsPanel";
import { shellItemClass } from "./shellItem";

function useTightestPercent(): number | null {
  const state = useUsageLimits();
  const now = useClock(state.agents.length > 0 ? nextResetAt(state.agents, Date.now()) : null);
  const windows = state.agents.flatMap((snapshot) => compactWindows(effectiveSnapshot(snapshot, now))).filter(isWindowCurrent);
  const tightest = tightestWindow(windows);
  return tightest ? usedPercent(tightest) : null;
}

export function RailLimitsMeter() {
  const open = useStore(limitsPanelStore);
  const used = useTightestPercent();
  const severity = used === null ? "neutral" : severityFor(used);
  const shortcut = commandKeys("limits");

  return (
    <Popover open={open} onOpenChange={setLimitsPanelOpen}>
      <Hint label={t("limitsPanel.show")} keys={shortcut?.keys} sequence={shortcut?.sequence} side="right">
        <PopoverTrigger asChild>
          <Button
            type="button"
            variant="ghost"
            data-sidebar-row=""
            data-sidebar-item=""
            data-testid="rail-limits"
            data-severity={severity}
            aria-label={used === null ? undefined : t("limitsPanel.usedLabel", { percent: used })}
            className={cn(
              shellItemClass,
              "min-h-9 gap-2.5 rounded-lg px-[9px] text-[13px] whitespace-nowrap",
              "max-[720px]:size-11 max-[720px]:justify-center max-[720px]:p-0",
              open && "bg-raised text-text"
            )}
          >
            <Gauge className={cn("size-[18px] flex-none", severityTextClass[severity])} strokeWidth={1.8} aria-hidden="true" />
            <span className="min-w-0 overflow-hidden transition-opacity duration-base max-[720px]:sr-only group-data-[collapsed=true]/rail:opacity-0">{t("limitsPanel.title")}</span>
          </Button>
        </PopoverTrigger>
      </Hint>
      <PopoverContent side="right" align="end" sideOffset={10} className="w-[430px] max-w-[calc(100vw-24px)] p-4" aria-label={t("limitsPanel.title")}>
        <LimitsPanel />
      </PopoverContent>
    </Popover>
  );
}
