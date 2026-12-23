import { Trash2 } from "lucide-react";
import { useState } from "react";
import { t } from "@/i18n";
import { DeleteLaneDialog } from "./DeleteLaneDialog";
import { IconAction } from "../../../components/IconAction";
import type { RadarLaneModel } from "../../../domain/radar/workspaceRadar";

interface DeleteLaneButtonProps {
  repositoryId: string;
  lane: RadarLaneModel;
  className?: string;
}

export function DeleteLaneButton({ repositoryId, lane, className }: DeleteLaneButtonProps) {
  const [open, setOpen] = useState(false);

  if (lane.isMain) {
    return null;
  }

  return (
    <>
      <IconAction
        label={t("radar.lane.deleteShort")}
        accessibleLabel={t("radar.lane.delete", { label: lane.label })}
        size="icon-sm"
        className={className}
        onClick={(event) => {
          event.stopPropagation();
          setOpen(true);
        }}
      >
        <Trash2 className="size-4" aria-hidden="true" />
      </IconAction>
      <DeleteLaneDialog lane={open ? { repositoryId, id: lane.id, label: lane.label } : null} onClose={() => setOpen(false)} />
    </>
  );
}
