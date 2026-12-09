import { Images } from "lucide-react";
import { Button } from "@/components/ui/button";
import { useOutputsTotal } from "./useOutputsTotal";

interface OutputsButtonProps {
  sessionId: string;
  onOpen: () => void;
}

export function OutputsButton({ sessionId, onOpen }: OutputsButtonProps) {
  const total = useOutputsTotal(sessionId);
  return (
    <Button variant="ghost" className="mr-1" onClick={onOpen}>
      <Images />
      {total === null ? "Outputs" : `Outputs (${total})`}
    </Button>
  );
}
