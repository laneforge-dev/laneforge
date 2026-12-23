import { createContext, useContext } from "react";

interface TopbarSlotValue {
  element: HTMLElement | null;
}

export const TopbarSlotContext = createContext<TopbarSlotValue | null>(null);

export function useTopbarSlot(): TopbarSlotValue | null {
  return useContext(TopbarSlotContext);
}
