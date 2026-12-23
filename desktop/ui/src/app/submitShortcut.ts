import { currentPlatform } from "../lib/keys";

const echoWindowMs = 300;

let lastSubmitKeyAt = Number.NEGATIVE_INFINITY;

function isSubmitKey(event: KeyboardEvent): boolean {
  return event.key === "Enter" && (event.metaKey || event.ctrlKey);
}

export function noteSubmitKey(event: KeyboardEvent): void {
  if (event.isTrusted && isSubmitKey(event)) {
    lastSubmitKeyAt = performance.now();
  }
}

export function forwardSubmitShortcut(): boolean {
  if (performance.now() - lastSubmitKeyAt < echoWindowMs) {
    return false;
  }

  const target = document.activeElement ?? document.body;
  const mac = currentPlatform() === "mac";
  target.dispatchEvent(
    new KeyboardEvent("keydown", { key: "Enter", code: "Enter", metaKey: mac, ctrlKey: !mac, bubbles: true, cancelable: true, composed: true })
  );
  return true;
}
