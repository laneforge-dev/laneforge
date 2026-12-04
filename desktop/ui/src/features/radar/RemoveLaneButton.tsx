import { Trash2 } from "lucide-react";
import { useState } from "react";
import { Button } from "@/components/ui/button";
import { RemoveLaneDialog } from "./RemoveLaneDialog";
import type { RadarLaneModel } from "./workspaceRadar";

interface RemoveLaneButtonProps {
  repositoryId: string;
  lane: RadarLaneModel;
  className?: string;
}

export function RemoveLaneButton({ repositoryId, lane, className }: RemoveLaneButtonProps) {
  const [open, setOpen] = useState(false);

  if (lane.isMain) {
    return null;
  }

  return (
    <>
      <Button
        variant="ghost"
        size="sm"
        aria-label={`Remove ${lane.label}`}
        className={className}
        onClick={(event) => {
          event.stopPropagation();
          setOpen(true);
        }}
      >
        <Trash2 className="size-4" aria-hidden="true" />
      </Button>
      <RemoveLaneDialog
        lane={open ? { repositoryId, id: lane.id, label: lane.label, branch: lane.branch } : null}
        onClose={() => setOpen(false)}
      />
    </>
  );
}
