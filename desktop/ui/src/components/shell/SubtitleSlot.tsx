import { useCallback, type Ref } from "react";
import { assignRef } from "@/lib/assignRef";
import { markWhileCramped } from "./markWhileCramped";

export function SubtitleSlot({ slotRef, className }: { slotRef: Ref<HTMLParagraphElement>; className: string }) {
  const attach = useCallback(
    (element: HTMLParagraphElement) => {
      const release = assignRef(slotRef, element);
      const stop = markWhileCramped(element);
      return () => {
        stop();
        release();
      };
    },
    [slotRef]
  );
  return <p ref={attach} data-slot="topbar-subtitle" className={`${className} empty:hidden`} />;
}
