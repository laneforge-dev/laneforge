const appOverlayAttribute = "data-app-overlay";
const windowOverlayAttribute = "data-window-overlay";

const modalSelector = [
  "[data-slot=dialog-content]",
  "[data-slot=sheet-content]",
  "[data-slot=popover-content]",
  "[role=dialog]",
  "[role=alertdialog]",
  "[role=menu]",
  "[data-slot=select-content]"
].join(",");

export const overlaySelector = `${modalSelector},[${appOverlayAttribute}]`;

function isOpen(element: Element): boolean {
  return element.getAttribute("data-state") !== "closed";
}

const layerSelector = ["[data-slot=dialog-content]", "[data-slot=sheet-content]", "[data-slot=alert-dialog-content]", "[role=alertdialog]"].join(",");

function topmostLayer(): Element | null {
  return [...document.querySelectorAll(layerSelector)].filter(isOpen).at(-1) ?? null;
}

export function inTopmostLayer(element: Element | null): boolean {
  const top = topmostLayer();
  return top === null || (element !== null && top.contains(element));
}

export function windowBlocked(): boolean {
  return document.querySelector(`[${windowOverlayAttribute}]`) !== null;
}

export function modalOpen(): boolean {
  return [...document.querySelectorAll(modalSelector)].some((element) => isOpen(element) && !element.closest(`[${appOverlayAttribute}]`));
}

function appOverlayOpen(): boolean {
  return [...document.querySelectorAll(`[${appOverlayAttribute}]`)].some(isOpen);
}

export function overlayOpen(): boolean {
  return windowBlocked() || modalOpen() || appOverlayOpen();
}

const tooltipEscapes = new WeakSet<Event>();

export function markTooltipEscape(event: Event) {
  tooltipEscapes.add(event);
}

export function keyHandledElsewhere(event: KeyboardEvent): boolean {
  return event.defaultPrevented && !tooltipEscapes.has(event);
}
