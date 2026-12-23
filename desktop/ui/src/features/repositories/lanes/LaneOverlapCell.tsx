import { useEffect, useRef, useState } from "react";
import { Bot, Eye } from "lucide-react";
import { IconAction } from "@/components/IconAction";
import { StatusIcon } from "@/components/StatusIcon";
import { Button } from "@/components/ui/button";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { t } from "@/i18n";
import type { LanePartner } from "../../../domain/radar/laneRows";

const hoverDelayMs = 150;

interface LaneOverlapCellProps {
  laneLabel: string;
  partners: LanePartner[];
  canAsk: boolean;
  onView: () => void;
  onAsk: () => void;
}

export function LaneOverlapCell({ laneLabel, partners, canAsk, onView, onAsk }: LaneOverlapCellProps) {
  const [open, setOpen] = useState(false);
  const timer = useRef<number | null>(null);

  useEffect(() => () => {
    if (timer.current !== null) {
      window.clearTimeout(timer.current);
    }
  }, []);

  if (partners.length === 0) {
    return (
      <span className="text-muted-foreground" role="img" aria-label={t("radar.lanes.overlaps.none")}>
        {t("radar.lanes.none")}
      </span>
    );
  }

  const schedule = (next: boolean) => {
    if (timer.current !== null) {
      window.clearTimeout(timer.current);
    }
    timer.current = window.setTimeout(() => setOpen(next), hoverDelayMs);
  };

  const first = partners[0];
  const label = t("radar.lanes.overlaps.label", { lane: laneLabel, lanes: partners.map((partner) => partner.label).join(", ") });

  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild>
        <Button
          variant="ghost"
          size="xs"
          data-lane-overlaps=""
          className="h-6 min-h-6 max-w-full min-w-0 justify-start gap-1.5 px-1 text-left font-normal text-text"
          onClick={(event) => event.stopPropagation()}
          onKeyDown={(event) => event.stopPropagation()}
          onMouseEnter={() => schedule(true)}
          onMouseLeave={() => schedule(false)}
        >
          <span className="min-w-0 truncate">{t("radar.lanes.overlaps.first", { lane: first.label })}</span>
          {partners.length > 1 && (
            <span className="flex-none rounded-md bg-raised px-1 font-mono text-[11px] leading-4 text-muted-foreground tabular-nums">
              {t("radar.lanes.overlaps.more", { count: partners.length - 1 })}
            </span>
          )}
          <span className="sr-only">{label}</span>
        </Button>
      </PopoverTrigger>
      <PopoverContent
        align="start"
        aria-label={t("radar.lanes.overlaps.list")}
        className="w-72 p-0"
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => schedule(true)}
        onMouseLeave={() => schedule(false)}
        onOpenAutoFocus={(event) => event.preventDefault()}
      >
        <ul aria-label={t("radar.lanes.overlaps.list")} className="grid gap-1 p-3">
          {partners.map((partner) => (
            <li key={partner.laneId} className="flex min-w-0 items-center gap-2 text-xs">
              <StatusIcon
                tone={partner.risk === "high" ? "error" : "warning"}
                aria-label={t(partner.risk === "high" ? "radar.lanes.overlaps.high" : "radar.lanes.overlaps.medium")}
              />
              <span className="min-w-0 truncate">{partner.label}</span>
              <span className="ml-auto flex-none text-muted-foreground tabular-nums">{t("radar.lanes.overlaps.files", { count: partner.files.length })}</span>
            </li>
          ))}
        </ul>
        <div className="flex items-center justify-end gap-1 border-t border-divider px-2 py-1.5">
          <IconAction label={t("radar.lanes.overlaps.view")} onClick={onView}>
            <Eye aria-hidden="true" />
          </IconAction>
          {canAsk && (
            <IconAction
              label={t("radar.lanes.overlaps.ask")}
              onClick={() => {
                setOpen(false);
                onAsk();
              }}
            >
              <Bot aria-hidden="true" />
            </IconAction>
          )}
        </div>
      </PopoverContent>
    </Popover>
  );
}
