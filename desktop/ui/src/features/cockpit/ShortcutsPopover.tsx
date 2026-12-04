import { Keyboard } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Hint } from "../../components/Hint";
import { currentPlatform, keyLabel } from "../../lib/keys";

function shortcuts(): [string, string][] {
  return [
    ["Jump to session", keyLabel({ key: "1–9", mod: true })],
    ["Next session", "J"],
    ["Previous session", "K"],
    ["Leave chat", "Esc"]
  ];
}

export function ShortcutsPopover() {
  return (
    <>
      <Hint label="Keyboard shortcuts" side="bottom">
        <Button
          variant="ghost"
          size="icon"
          aria-label="Keyboard shortcuts"
          popoverTarget="cockpit-shortcuts"
          className="font-mono text-[15px]"
        >
          {currentPlatform() === "mac" ? "⌘" : <Keyboard aria-hidden="true" />}
        </Button>
      </Hint>
      <div
        id="cockpit-shortcuts"
        popover="auto"
        className="fixed inset-[72px_24px_auto_auto] m-0 w-[min(300px,calc(100vw-32px))] rounded-[var(--r-md)] border border-line-strong bg-surface px-4 py-3 text-text shadow-overlay"
      >
        <h3 className="mb-2">Keyboard shortcuts</h3>
        <ul className="m-0 grid list-none gap-2 p-0">
          {shortcuts().map(([label, key]) => (
            <li key={label} className="flex items-baseline justify-between gap-4">
              <span>{label}</span>
              <kbd className="font-mono tracking-[.04em] text-muted-foreground">{key}</kbd>
            </li>
          ))}
        </ul>
      </div>
    </>
  );
}
