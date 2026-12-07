import { Button } from "@/components/ui/button";
import { Dialog, DialogClose, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { keyLabel } from "../../lib/keys";
import { chatCommands, type ChatCommandName } from "./chatCommands";

interface ChatHelpDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
}

const categories: Record<ChatCommandName, string> = {
  stop: "Session",
  end: "Session",
  clear: "Session",
  mode: "Safety",
  diff: "Navigate",
  radar: "Navigate",
  cost: "Info",
  usage: "Info",
  help: "Info"
};

function keys(): [string, string][] {
  return [
    ["↩", "Send the message"],
    [keyLabel({ key: "↩", shift: true }), "New line"],
    ["↑", "Edit your last message (empty box)"],
    ["esc", "Stop the current turn"],
    [keyLabel({ key: ".", mod: true }), "Stop the current turn"]
  ];
}

const rowClass = "grid grid-cols-[13ch_minmax(0,1fr)_auto] items-center gap-3 border-b border-line py-3 last:border-b-0";

export function ChatHelpDialog({ open, onOpenChange }: ChatHelpDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent showCloseButton={false}>
        <DialogHeader>
          <DialogTitle>Chat commands</DialogTitle>
          <DialogDescription className="mt-1">Type a command in the composer to change the session.</DialogDescription>
        </DialogHeader>
        <div>
          {chatCommands.map((command) => (
            <div key={command.name} className={rowClass}>
              <code>
                /{command.name}
                {command.argument && <span className="text-muted-foreground"> &lt;{command.argument}&gt;</span>}
              </code>
              <span>{command.description}</span>
              <small className="text-muted-foreground">{categories[command.name]}</small>
            </div>
          ))}
          {keys().map(([key, description]) => (
            <div key={description + key} className={rowClass}>
              <kbd className="font-mono text-muted-foreground">{key}</kbd>
              <span>{description}</span>
              <small className="text-muted-foreground">Key</small>
            </div>
          ))}
        </div>
        <DialogFooter>
          <DialogClose asChild>
            <Button>Close</Button>
          </DialogClose>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
