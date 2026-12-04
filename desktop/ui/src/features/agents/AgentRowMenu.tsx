import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import type { AgentSession } from "../../api/types/agents";
import { navigate } from "../../router/useRoute";
import { archiveAgent, stopAgent, unarchiveAgent } from "../../state/actions";
import { canToggleSessionArchive } from "./sessionArchive";

interface AgentRowMenuProps {
  session: AgentSession;
  title: string;
  open?: boolean;
  onOpenChange?: (open: boolean) => void;
}

export function AgentRowMenu({ session, title, open, onOpenChange }: AgentRowMenuProps) {
  const running = session.status === "Running" || session.status === "Starting";
  const stop = async () => {
    try {
      await stopAgent(session.id);
      toast.success(`Stopped ${title}`);
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "The agent could not be stopped.");
    }
  };

  const toggleArchive = async () => {
    try {
      if (session.archivedAt) {
        await unarchiveAgent(session.id);
        toast.success(`Restored ${title}`);
      } else {
        await archiveAgent(session.id);
        toast.success(`Archived ${title}`);
      }
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "The session could not be updated.");
    }
  };

  return (
    <DropdownMenu open={open} onOpenChange={onOpenChange}>
      <DropdownMenuTrigger asChild>
        <Button variant="ghost" size="sm" aria-label={`More actions for ${title}`} className="relative z-[1]">
          ⋯
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        <DropdownMenuItem onSelect={() => navigate({ name: "agent", id: session.id })}>Open session</DropdownMenuItem>
        {session.repositoryId && session.laneId && (
          <DropdownMenuItem
            onSelect={() => navigate({ name: "diff", repositoryId: session.repositoryId!, laneId: session.laneId!, path: null })}
          >
            Open diff
          </DropdownMenuItem>
        )}
        {canToggleSessionArchive(session) && (
          <DropdownMenuItem onSelect={() => void toggleArchive()}>{session.archivedAt ? "Unarchive" : "Archive"}</DropdownMenuItem>
        )}
        {running && session.kind === "Managed" && (
          <>
            <DropdownMenuSeparator />
            <DropdownMenuItem variant="destructive" onSelect={() => void stop()}>
              Stop agent
            </DropdownMenuItem>
          </>
        )}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
