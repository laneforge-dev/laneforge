import { createContext, useContext } from "react";

export type PaneReveal = (panel: HTMLElement) => void;

export interface PaneControls {
  collapsed: boolean;
  expand: (reveal?: PaneReveal) => void;
  searchOpen: boolean;
  setSearchOpen: (open: boolean) => void;
}

export const paneSearchSelector = "[data-slot=pane-header] input";

export const focusPaneSearch: PaneReveal = (panel) => {
  const field = panel.querySelector<HTMLInputElement>(paneSearchSelector);
  field?.focus();
  field?.select();
};

export const PaneContext = createContext<PaneControls>({ collapsed: false, expand: (reveal) => reveal?.(document.body), searchOpen: false, setSearchOpen: () => undefined });

export function usePane(): PaneControls {
  return useContext(PaneContext);
}
