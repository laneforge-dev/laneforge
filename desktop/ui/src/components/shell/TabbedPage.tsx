import { createContext, useContext, useMemo, useState, type ReactNode } from "react";
import { createPortal } from "react-dom";
import { CrossFade } from "@/components/motion";
import { UnderlineTabs, type UnderlineTab } from "@/components/ui/underline-tabs";
import { Topbar } from "./Topbar";

interface PageHeaderSlots {
  subtitle: HTMLElement | null;
  actions: HTMLElement | null;
}

const PageHeaderSlotsContext = createContext<PageHeaderSlots | null>(null);

interface TabbedPageProps<T extends string> {
  title: ReactNode;
  label?: string;
  tabsLabel: string;
  tabs: UnderlineTab<T>[];
  value: T;
  onChange: (value: T) => void;
  panelLabel: string;
  children: ReactNode;
}

export function TabbedPage<T extends string>({ title, label, tabsLabel, tabs, value, onChange, panelLabel, children }: TabbedPageProps<T>) {
  const [subtitle, setSubtitle] = useState<HTMLElement | null>(null);
  const [actions, setActions] = useState<HTMLElement | null>(null);
  const slots = useMemo(() => ({ subtitle, actions }), [subtitle, actions]);

  return (
    <section className="flex h-full min-w-0 flex-col" aria-label={label}>
      <Topbar
        title={title}
        subtitleSlot={setSubtitle}
        actionsSlot={setActions}
        tabs={<UnderlineTabs<T> label={tabsLabel} value={value} onChange={onChange} items={tabs} inline />}
      />
      <CrossFade value={value} role="tabpanel" aria-label={panelLabel} className="flex min-h-0 flex-1 flex-col">
        <PageHeaderSlotsContext.Provider value={slots}>{children}</PageHeaderSlotsContext.Provider>
      </CrossFade>
    </section>
  );
}

interface PageHeaderProps {
  subtitle?: ReactNode;
  children?: ReactNode;
}

export function PageHeader({ subtitle, children }: PageHeaderProps) {
  const slots = useContext(PageHeaderSlotsContext);
  return (
    <>
      {slots?.subtitle && subtitle ? createPortal(subtitle, slots.subtitle) : null}
      {slots?.actions && children ? createPortal(children, slots.actions) : null}
    </>
  );
}
