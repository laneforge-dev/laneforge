type InputModality = "keyboard" | "pointer";

export const quietFocusAttribute = "data-quiet-focus";
const inputModalityAttribute = "data-input-modality";

const modifierKeys = new Set(["Shift", "Control", "Alt", "Meta", "CapsLock", "Fn"]);
const textInputTypes = new Set(["text", "search", "email", "url", "tel", "password", "number", "date", "datetime-local", "month", "time", "week"]);

const navigationKeys = new Set(["Tab", "ArrowUp", "ArrowDown", "ArrowLeft", "ArrowRight", "Home", "End"]);

let lastModality: InputModality = "pointer";
let pressedElement: Element | null = null;
let navigationKeyHeld = false;

function setModality(next: InputModality) {
  lastModality = next;
  const root = typeof document === "undefined" ? null : document.documentElement;
  if (root && root.getAttribute(inputModalityAttribute) !== next) {
    root.setAttribute(inputModalityAttribute, next);
  }
}

function isTextEntry(element: HTMLElement): boolean {
  if (element instanceof HTMLInputElement) {
    return textInputTypes.has(element.type);
  }
  return element instanceof HTMLTextAreaElement || element.isContentEditable;
}

function pressedDirectly(element: HTMLElement): boolean {
  if (!pressedElement) {
    return false;
  }
  return element.contains(pressedElement) || pressedElement.closest("label")?.control === element;
}

function rememberPress(target: EventTarget | null) {
  pressedElement = target instanceof Element ? target : null;
  setTimeout(() => {
    if (pressedElement === target) {
      pressedElement = null;
    }
  });
}

function markFocus(element: HTMLElement) {
  if (lastModality === "pointer" && !(isTextEntry(element) && pressedDirectly(element))) {
    element.setAttribute(quietFocusAttribute, "");
  } else {
    element.removeAttribute(quietFocusAttribute);
  }
}

if (typeof document !== "undefined") {
  document.addEventListener(
    "keydown",
    (event) => {
      if (modifierKeys.has(event.key)) {
        return;
      }
      setModality("keyboard");
      navigationKeyHeld = navigationKeys.has(event.key) && !event.metaKey && !event.ctrlKey && !event.altKey;
      if (navigationKeyHeld) {
        document.activeElement?.removeAttribute(quietFocusAttribute);
      }
    },
    true
  );
  document.addEventListener(
    "keyup",
    (event) => {
      if (navigationKeys.has(event.key)) {
        navigationKeyHeld = false;
      }
    },
    true
  );
  document.addEventListener(
    "pointerdown",
    (event) => {
      setModality("pointer");
      navigationKeyHeld = false;
      rememberPress(event.target);
    },
    true
  );
  window.addEventListener("blur", () => {
    navigationKeyHeld = false;
  });
  document.addEventListener("click", (event) => rememberPress(event.target), true);
  document.addEventListener(
    "focusin",
    (event) => {
      if (event.target instanceof HTMLElement) {
        markFocus(event.target);
      }
    },
    true
  );
  document.addEventListener(
    "focusout",
    (event) => {
      if (event.target instanceof Element) {
        event.target.removeAttribute(quietFocusAttribute);
      }
    },
    true
  );
}

export function noteKeyboardCommand(): void {
  setModality("keyboard");
  pressedElement = null;
}

export function lastInputWasPointer(): boolean {
  return lastModality === "pointer";
}

export function focusCameFromKeyboardNavigation(): boolean {
  return lastModality === "keyboard" && navigationKeyHeld;
}

export function focusWithoutRing(element: Element | null) {
  if (element instanceof HTMLElement && element.isConnected) {
    element.focus({ preventScroll: true, focusVisible: false } as FocusOptions);
  }
}

export function focusQuietly(element: HTMLElement) {
  element.focus({ focusVisible: false } as FocusOptions);
  element.setAttribute(quietFocusAttribute, "");
}
