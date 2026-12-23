import { Search } from "lucide-react";
import type { ReactNode } from "react";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { keyParts } from "../../lib/keys";
import { PaneStripButton } from "./PaneStrip";
import { usePane } from "./paneContext";

interface PaneSearchFlyoutProps {
  label: string;
  children: ReactNode;
}

export function PaneSearchFlyout({ label, children }: PaneSearchFlyoutProps) {
  const { searchOpen, setSearchOpen } = usePane();
  return (
    <Popover open={searchOpen} onOpenChange={setSearchOpen}>
      <PopoverTrigger asChild>
        <PaneStripButton label={label} keys={keyParts({ key: "F", mod: true })} icon={<Search strokeWidth={1.8} aria-hidden="true" />} selected={searchOpen} data-pane-search-trigger="" />
      </PopoverTrigger>
      <PopoverContent side="right" align="start" sideOffset={10} data-pane-search-flyout="" className="grid w-[320px] max-w-[calc(100vw-24px)] gap-2 p-2" aria-label={label}>
        {children}
      </PopoverContent>
    </Popover>
  );
}
