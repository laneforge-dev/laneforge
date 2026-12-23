import { useEffect, useState } from "react";
import { isTauri } from "../api/hostConnection";
import { currentPlatform } from "../lib/keys";
import { commandForSequence, commandForShortcut, nativeMenuCommands, sequenceLeader, type AppCommandId } from "./appCommands";
import { runMenuCommand } from "./menuCommands";
import { overlayOpen } from "../lib/overlays";
import { noteSubmitKey } from "./submitShortcut";

export const sequenceTimeoutMs = 1200;

interface ShortcutHandlerOptions {
  run: (command: AppCommandId) => void;
  onPendingChange: (pending: boolean) => void;
  handlesModifier: (command: AppCommandId) => boolean;
}

const textEntry = "input, textarea, select, [contenteditable]:not([contenteditable='false'])";

function isBlocked(target: EventTarget | null): boolean {
  const element = target instanceof Element ? target : null;
  return element?.closest(textEntry) != null || overlayOpen();
}

export function createShortcutHandler({ run, onPendingChange, handlesModifier }: ShortcutHandlerOptions) {
  let pending = false;
  let timer: ReturnType<typeof setTimeout> | undefined;

  const setPending = (next: boolean) => {
    clearTimeout(timer);
    if (next) {
      timer = setTimeout(() => setPending(false), sequenceTimeoutMs);
    }
    if (pending !== next) {
      pending = next;
      onPendingChange(next);
    }
  };

  const onKeyDown = (event: KeyboardEvent) => {
    if (event.defaultPrevented || event.isComposing) {
      return;
    }

    if (event.metaKey || event.ctrlKey) {
      setPending(false);
      const command = commandForShortcut(event);
      if (command && handlesModifier(command)) {
        event.preventDefault();
        run(command);
      }
      return;
    }

    if (event.altKey || event.repeat || isBlocked(event.target)) {
      setPending(false);
      return;
    }

    if (pending) {
      setPending(false);
      const command = commandForSequence(event.key);
      if (command) {
        event.preventDefault();
        run(command);
      }
      return;
    }

    if (event.key === "?") {
      event.preventDefault();
      run("shortcuts");
      return;
    }

    if (event.key === sequenceLeader && !event.shiftKey) {
      event.preventDefault();
      setPending(true);
    }
  };

  return { onKeyDown, dispose: () => clearTimeout(timer) };
}

export function webHandlesModifier(nativeMenu: boolean): (command: AppCommandId) => boolean {
  return (command) => !nativeMenu || !nativeMenuCommands.has(command);
}

function hasNativeMenu(): boolean {
  return isTauri() && currentPlatform() === "mac";
}

export function useGlobalShortcuts(): boolean {
  const [pending, setPending] = useState(false);

  useEffect(() => {
    const handler = createShortcutHandler({ run: runMenuCommand, onPendingChange: setPending, handlesModifier: webHandlesModifier(hasNativeMenu()) });
    window.addEventListener("keydown", noteSubmitKey, true);
    window.addEventListener("keydown", handler.onKeyDown);
    return () => {
      window.removeEventListener("keydown", noteSubmitKey, true);
      window.removeEventListener("keydown", handler.onKeyDown);
      handler.dispose();
    };
  }, []);

  return pending;
}
