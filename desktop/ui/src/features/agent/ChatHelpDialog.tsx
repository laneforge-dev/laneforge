import { Button } from "@/components/ui/button";
import { Dialog, DialogClose, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { t, type MessageKey } from "@/i18n";
import { keyLabel } from "../../lib/keys";
import { chatCommands, type ChatCommandName } from "./chatCommands";
import { InlineCode } from "../../components/Code";

interface ChatHelpDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
}

const categories: Record<ChatCommandName, MessageKey> = {
  stop: "agent.chat.help.category.session",
  end: "agent.chat.help.category.session",
  clear: "agent.chat.help.category.session",
  mode: "agent.chat.help.category.safety",
  diff: "agent.chat.help.category.navigate",
  cost: "agent.chat.help.category.info",
  usage: "agent.chat.help.category.info",
  help: "agent.chat.help.category.info"
};

function keys(): [string, string][] {
  return [
    [keyLabel({ key: "↩", mod: true }), t("agent.chat.help.key.send")],
    ["↩", t("agent.chat.help.key.newLine")],
    ["↑", t("agent.chat.help.key.editLast")],
    [t("agent.prompt.escKey"), t("agent.chat.help.key.stop")],
    [keyLabel({ key: ".", mod: true }), t("agent.chat.help.key.stop")],
    ["A", t("agent.chat.help.key.allowOnce")],
    [keyLabel({ key: "A", shift: true }), t("agent.chat.help.key.allowForSession")],
    ["D", t("agent.chat.help.key.deny")]
  ];
}

const rowClass = "grid min-h-8 grid-cols-[13ch_minmax(0,1fr)_auto] items-center gap-3 rounded-md px-2 py-1.5";

export function ChatHelpDialog({ open, onOpenChange }: ChatHelpDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent showCloseButton={false}>
        <DialogHeader>
          <DialogTitle>{t("agent.chat.help.title")}</DialogTitle>
          <DialogDescription className="mt-1">
            {t("agent.chat.help.description")} {t("agent.chat.help.ownCommands")}
          </DialogDescription>
        </DialogHeader>
        <div className="grid gap-px">
          {chatCommands.map((command) => (
            <div key={command.name} className={rowClass}>
              <InlineCode className="w-fit">
                /{command.name}
                {command.argument && <span className="text-muted-foreground"> &lt;{command.argument}&gt;</span>}
              </InlineCode>
              <span>{t(command.description)}</span>
              <small className="text-muted-foreground">{t(categories[command.name])}</small>
            </div>
          ))}
          {keys().map(([key, description]) => (
            <div key={description + key} className={rowClass}>
              <kbd className="font-mono text-muted-foreground">{key}</kbd>
              <span>{description}</span>
              <small className="text-muted-foreground">{t("agent.chat.help.category.key")}</small>
            </div>
          ))}
        </div>
        <DialogFooter>
          <DialogClose asChild>
            <Button variant="outline">{t("common.close")}</Button>
          </DialogClose>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
