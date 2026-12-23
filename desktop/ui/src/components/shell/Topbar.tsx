import type { ReactNode, Ref } from "react";
import { createPortal } from "react-dom";
import { ArrowLeft, PanelLeftClose, PanelLeftOpen } from "lucide-react";
import { t } from "@/i18n";
import { commandKeys } from "../keyboard/shortcutKeys";
import { HeaderAction } from "../HeaderAction";
import { togglePane, usePaneHidden } from "../../state/sidebar";
import { SubtitleSlot } from "./SubtitleSlot";
import { useTopbarSlot } from "./TopbarSlot";
import { markWhileCramped } from "./markWhileCramped";
import { pageHeadingAttribute } from "./pageHeading";

interface TopbarProps {
  title: ReactNode;
  subtitle?: ReactNode;
  children?: ReactNode;
  onBack?: () => void;
  backLabel?: string;
  subtitleSlot?: Ref<HTMLParagraphElement>;
  actionsSlot?: Ref<HTMLDivElement>;
  tabs?: ReactNode;
}

const stickyClass = "sticky top-0 z-20 flex-none";
const subtitleClass = "focus-room min-w-0 shrink-[2] truncate text-[13px] text-muted-foreground data-[cramped]:invisible max-[720px]:hidden";
const actionsClass = "flex min-w-0 flex-none items-center gap-2";

export function Topbar({ title, subtitle, children, onBack, backLabel, subtitleSlot, actionsSlot, tabs }: TopbarProps) {
  const slot = useTopbarSlot();
  const header = (
    <header
      data-tauri-drag-region
      data-slot="topbar"
      className={`${stickyClass} @container/topbar flex h-[var(--page-header-height)] flex-none items-center gap-3 border-b border-divider bg-bg px-4 max-[720px]:px-3`}
    >
      {onBack && <HeaderAction label={backLabel ?? t("command.back")} icon={<ArrowLeft aria-hidden="true" />} size="icon-sm" className="size-8 flex-none" onClick={onBack} />}
      {slot && <PaneToggle />}
      {tabs ? (
        <>
          <div className="flex min-w-12 shrink-[999] items-baseline">
            <h2 {...{ [pageHeadingAttribute]: "" }} tabIndex={-1} className="min-w-0 truncate rounded-sm text-[14px] font-semibold leading-5 tracking-normal outline-none">
              {title}
            </h2>
          </div>
          <div data-slot="topbar-tabs" className="-mb-px flex min-w-0 self-stretch overflow-x-auto overflow-y-hidden [scrollbar-width:none]">{tabs}</div>
          <div className="flex min-w-0 flex-1 items-baseline justify-end gap-2 self-stretch pt-[15px] max-[1100px]:[&>p]:hidden" data-tauri-drag-region>
            {subtitle && <p ref={markWhileCramped} className={subtitleClass}>{subtitle}</p>}
            {subtitleSlot && <SubtitleSlot slotRef={subtitleSlot} className={subtitleClass} />}
          </div>
        </>
      ) : (
        <div className="mr-auto flex min-w-40 flex-1 items-baseline gap-2 @max-[640px]/topbar:min-w-24" data-tauri-drag-region>
          <h2 {...{ [pageHeadingAttribute]: "" }} tabIndex={-1} className="min-w-0 max-w-full shrink-0 truncate rounded-sm text-[14px] font-semibold leading-5 tracking-normal outline-none">
            {title}
          </h2>
          {subtitle && <p ref={markWhileCramped} className={subtitleClass}>{subtitle}</p>}
          {subtitleSlot && <SubtitleSlot slotRef={subtitleSlot} className={subtitleClass} />}
        </div>
      )}
      <div className={`${actionsClass} empty:hidden`}>
        {children && <div className={actionsClass}>{children}</div>}
        {actionsSlot && <div ref={actionsSlot} data-slot="topbar-actions" className={`${actionsClass} empty:hidden`} />}
      </div>
    </header>
  );

  if (slot) {
    return slot.element ? createPortal(header, slot.element) : null;
  }

  return header;
}

function PaneToggle() {
  const hidden = usePaneHidden();
  return (
    <HeaderAction
      label={t(hidden ? "pane.expand" : "pane.collapse")}
      icon={hidden ? <PanelLeftOpen strokeWidth={1.8} aria-hidden="true" /> : <PanelLeftClose strokeWidth={1.8} aria-hidden="true" />}
      keys={commandKeys("toggle-pane")?.keys}
      size="icon-sm"
      aria-expanded={!hidden}
      data-pane-toggle=""
      className="-ml-1 size-8 flex-none"
      onClick={togglePane}
    />
  );
}
