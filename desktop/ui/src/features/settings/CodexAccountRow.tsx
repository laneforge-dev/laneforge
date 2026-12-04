import { Copy } from "lucide-react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { SettingsRow } from "./SettingsRow";

const loginCommand = "codex login";

interface CodexAccountRowProps {
  checking: boolean;
  onCheckAgain: () => void;
}

async function copyLoginCommand() {
  try {
    await navigator.clipboard.writeText(loginCommand);
    toast.success("Copied codex login.");
  } catch {
    toast.error("Couldn't copy. Type codex login in a terminal.");
  }
}

export function CodexAccountRow({ checking, onCheckAgain }: CodexAccountRowProps) {
  return (
    <SettingsRow
      label="Codex account"
      description={
        <>
          Codex isn't logged in. Run <span className="font-mono">{loginCommand}</span> in a terminal.
        </>
      }
    >
      <Button variant="outline" onClick={() => void copyLoginCommand()}>
        <Copy aria-hidden="true" />
        Copy command
      </Button>
      <Button variant="outline" disabled={checking} onClick={onCheckAgain}>
        Check again
      </Button>
    </SettingsRow>
  );
}
