import type { KeyboardEvent } from "react";

const itemSelector = "[data-sidebar-item]";
const rowSelector = "[data-sidebar-row]";
const groupSelector = "[data-sidebar-group]";

function headerItem(group: Element): HTMLElement | null {
  const header = group.querySelector<HTMLElement>(`:scope > ${rowSelector}`);
  if (!header) {
    return null;
  }
  return header.matches(itemSelector) ? header : header.querySelector<HTMLElement>(itemSelector);
}

function parentItem(item: HTMLElement): HTMLElement | null {
  const row = item.closest(rowSelector);
  let group = item.closest(groupSelector);
  if (group && row && group.querySelector(`:scope > ${rowSelector}`) === row) {
    group = group.parentElement?.closest(groupSelector) ?? null;
  }
  return group ? headerItem(group) : null;
}

function toggleOf(item: HTMLElement): HTMLElement | null {
  if (item.hasAttribute("aria-expanded")) {
    return item;
  }
  return item.closest(rowSelector)?.querySelector<HTMLElement>("[aria-expanded]") ?? null;
}

export function handleSidebarKeyDown(event: KeyboardEvent<HTMLElement>): void {
  const current = document.activeElement;
  if (!(current instanceof HTMLElement) || !current.matches(itemSelector)) {
    return;
  }

  const items = [...event.currentTarget.querySelectorAll<HTMLElement>(itemSelector)];
  const index = items.indexOf(current);
  const focus = (target: HTMLElement | null | undefined) => {
    if (target) {
      event.preventDefault();
      target.focus();
    }
  };
  const toggle = toggleOf(current);

  switch (event.key) {
    case "ArrowDown":
      focus(items[index + 1]);
      break;
    case "ArrowUp":
      focus(items[index - 1]);
      break;
    case "Home":
      focus(items[0]);
      break;
    case "End":
      focus(items[items.length - 1]);
      break;
    case "ArrowRight":
      if (toggle?.getAttribute("aria-expanded") === "false") {
        event.preventDefault();
        toggle.click();
      } else if (toggle) {
        focus(items[index + 1]);
      }
      break;
    case "ArrowLeft":
      if (toggle?.getAttribute("aria-expanded") === "true") {
        event.preventDefault();
        toggle.click();
      } else {
        focus(parentItem(current));
      }
      break;
  }
}
