const listRowSelector = "[data-sidebar-row][data-flip-key]";

export function pointerIsOverLaneList(): boolean {
  return document.querySelector(`${listRowSelector}:hover`) !== null;
}

export function isOnLaneList(target: EventTarget | null): boolean {
  return target instanceof Element && target.closest(listRowSelector) !== null;
}
