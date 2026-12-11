import { Trash2 } from "lucide-react";
import { useState } from "react";
import { Button } from "@/components/ui/button";
import { DeleteLaneDialog } from "./DeleteLaneDialog";
import type { RadarLaneModel } from "./workspaceRadar";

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
      <Button
        variant="ghost"
        size="sm"
        aria-label={`Delete ${lane.label}`}
        className={className}
        onClick={(event) => {
          event.stopPropagation();
          setOpen(true);
        }}
      >
        <Trash2 className="size-4" aria-hidden="true" />
      </Button>
      <DeleteLaneDialog
        lane={open ? { repositoryId, id: lane.id, label: lane.label } : null}
        onClose={() => setOpen(false)}
      />
    </>
  );
}
