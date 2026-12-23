import { Images } from "lucide-react";
import { t } from "@/i18n";
import { IconAction } from "../../../components/IconAction";
import { useOutputsTotal } from "./useOutputsTotal";

interface OutputsButtonProps {
  sessionId: string;
  onOpen: () => void;
}

export function OutputsButton({ sessionId, onOpen }: OutputsButtonProps) {
  const total = useOutputsTotal(sessionId);
  return (
    <IconAction
      label={t("agent.media.outputsTooltip")}
      accessibleLabel={total === null ? t("agent.media.outputs") : t("agent.media.outputsCount", { total })}
      size="icon-sm"
      className="relative"
      onClick={onOpen}
    >
      <Images aria-hidden="true" />
      {total !== null && total > 0 && (
        <span
          aria-hidden="true"
          data-outputs-count={total}
          className="absolute -top-0.5 -right-0.5 min-w-3.5 rounded-full bg-soft px-1 text-[9px] leading-3.5 font-medium text-text tabular-nums after:content-[attr(data-outputs-count)]"
        />
      )}
    </IconAction>
  );
}
