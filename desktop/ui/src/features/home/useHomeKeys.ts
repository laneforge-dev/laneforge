import { useEffect, useRef } from "react";
import type { AnswerPendingInputRequest } from "../../api/types/pendingInputs";
import { keyHandledElsewhere } from "../../lib/overlays";

interface HomeKeyActions {
  jump: (index: number) => void;
  move: (step: 1 | -1) => void;
  open: () => void;
  closePanel: () => boolean;
  focusFilter: () => void;
  nextWaiting: () => void;
  answer: (decision: AnswerPendingInputRequest["decision"]) => boolean;
}

const interactive = "input, textarea, select, [contenteditable], button, a, summary, [role=radio], [role=menuitem], [role=option], [role=combobox]";
const textEntry = "input, textarea, select, [contenteditable]";

function overlayOpen(): boolean {
  return document.querySelector("[role=dialog],[role=alertdialog],[role=menu]") !== null;
}

export function useHomeKeys(actions: HomeKeyActions) {
  const latest = useRef(actions);
  latest.current = actions;

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (keyHandledElsewhere(event) || event.isComposing) {
        return;
      }

      const current = latest.current;
      if ((event.metaKey || event.ctrlKey) && !event.shiftKey && !event.altKey && /^[1-9]$/.test(event.key)) {
        event.preventDefault();
        current.jump(Number(event.key) - 1);
        return;
      }

      const target = event.target instanceof Element ? event.target : null;
      if (event.metaKey || event.ctrlKey || event.altKey || target?.closest(textEntry) || overlayOpen()) {
        return;
      }

      const key = event.key;
      if ((key === "ArrowDown" || key === "ArrowUp") && target?.closest("[role=radio], [role=menuitem], [role=option], [role=combobox]")) {
        return;
      }

      if (key === "/" && !event.shiftKey) {
        event.preventDefault();
        current.focusFilter();
      } else if (key === "j" || key === "J" || key === "ArrowDown") {
        event.preventDefault();
        current.move(1);
      } else if (key === "k" || key === "K" || key === "ArrowUp") {
        event.preventDefault();
        current.move(-1);
      } else if ((key === "n" || key === "N") && !event.shiftKey) {
        event.preventDefault();
        current.nextWaiting();
      } else if ((key === "a" || key === "A") && current.answer(event.shiftKey ? "AllowForSession" : "Allow")) {
        event.preventDefault();
      } else if ((key === "d" || key === "D") && !event.shiftKey && current.answer("Deny")) {
        event.preventDefault();
      } else if (key === "Escape" && current.closePanel()) {
        event.preventDefault();
      } else if (key === "Enter" && !target?.closest(interactive)) {
        event.preventDefault();
        current.open();
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, []);
}
