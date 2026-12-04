import { useState } from "react";

function read(storageKey: string): Set<string> {
  try {
    const raw = window.localStorage.getItem(storageKey);
    return new Set(raw ? (JSON.parse(raw) as string[]) : []);
  } catch {
    return new Set();
  }
}

function write(storageKey: string, collapsed: Set<string>): void {
  try {
    window.localStorage.setItem(storageKey, JSON.stringify([...collapsed]));
  } catch {
    return;
  }
}

export interface CollapsedGroups {
  collapsed: Set<string>;
  toggle: (key: string) => void;
  expand: (keys: string[]) => void;
  collapseAll: (keys: string[]) => void;
  expandAll: () => void;
}

export function useCollapsedGroups(storageKey: string): CollapsedGroups {
  const [collapsed, setCollapsed] = useState(() => read(storageKey));

  const toggle = (key: string) =>
    setCollapsed((current) => {
      const next = new Set(current);
      if (!next.delete(key)) {
        next.add(key);
      }
      write(storageKey, next);
      return next;
    });

  const expand = (keys: string[]) =>
    setCollapsed((current) => {
      if (!keys.some((key) => current.has(key))) {
        return current;
      }

      const next = new Set(current);
      keys.forEach((key) => next.delete(key));
      write(storageKey, next);
      return next;
    });

  const replace = (next: Set<string>) => {
    write(storageKey, next);
    setCollapsed(next);
  };

  return {
    collapsed,
    toggle,
    expand,
    collapseAll: (keys) => replace(new Set(keys)),
    expandAll: () => replace(new Set())
  };
}
