import { useCallback, useEffect, useLayoutEffect, useRef, useState, type ReactNode } from "react";
import { QuietCard } from "@/components/QuietCard";
import { PanelLeftClose, PanelLeftOpen } from "lucide-react";
import { Button } from "@/components/ui/button";
import { CrossFade, SlidingNavList } from "@/components/motion";
import { Hint } from "../Hint";
import { handleSidebarKeyDown } from "./sidebarKeyboard";
import type { AppCommandId } from "../../app/appCommands";
import { narrowWindowStore } from "../../state/sidebar";
import { useStore } from "../../state/createStore";
import { keyHandledElsewhere } from "../../lib/overlays";
import { PaneStrip, PaneStripButton, PaneStripSeparator } from "./PaneStrip";
import { SidePane } from "./SidePane";

interface SubPageNavItem<T extends string> {
  id: T;
  label: string;
  icon: ReactNode;
  count?: number;
  description?: string;
}

export interface SubPageNavGroup<T extends string> {
  id: string;
  label: string;
  items: SubPageNavItem<T>[];
}

interface SubPagePane {
  hidden: boolean;
  onHiddenChange: (hidden: boolean) => void;
  expandLabel: string;
  collapseLabel: string;
  toggleCommand: AppCommandId;
}

interface SubPageLayoutProps<T extends string> {
  id: string;
  label: string;
  stripLabel: string;
  pane: SubPagePane;
  groups: SubPageNavGroup<T>[];
  value: T;
  onChange: (value: T) => void;
  children: ReactNode;
}

const compactWidth = 600;

function itemName(item: SubPageNavItem<string>): string {
  return item.description ? `${item.label}, ${item.description}` : item.label;
}

export const subPageNavItemClass = "relative h-8 min-h-8 w-full justify-start gap-2 rounded-md px-2 text-left hover:bg-raised aria-[current=page]:bg-raised aria-[current=page]:text-text";

function NavItem<T extends string>({ item, current, onSelect }: { item: SubPageNavItem<T>; current: boolean; onSelect: () => void }) {
  return (
    <Button
      variant="ghost"
      aria-current={current ? "page" : undefined}
      onClick={onSelect}
      data-sub-page={item.id}
      data-sidebar-item=""
      className={subPageNavItemClass}
    >
      <span aria-hidden="true" className="flex flex-none items-center [&_svg]:size-3.5">
        {item.icon}
      </span>
      <span aria-hidden={item.description ? true : undefined} className="min-w-0 flex-1 truncate">
        {item.label}
      </span>
      {item.description && <span className="sr-only">{itemName(item)}</span>}
      {item.count !== undefined && (item.description ? (
        <Hint label={item.description} side="right">
          <span aria-hidden="true" data-nav-count="" className="flex-none text-[11.5px] text-muted-foreground tabular-nums">
            {item.count}
          </span>
        </Hint>
      ) : (
        <span aria-hidden="true" className="flex-none text-[11.5px] text-muted-foreground tabular-nums">
          {item.count}
        </span>
      ))}
    </Button>
  );
}

function useCompact(element: HTMLElement | null): boolean {
  const [compact, setCompact] = useState(false);

  useLayoutEffect(() => {
    if (!element) {
      return;
    }

    const measure = () => {
      const width = element.getBoundingClientRect().width;
      setCompact(width > 0 && width <= compactWidth);
    };
    measure();
    const observer = new ResizeObserver(measure);
    observer.observe(element);
    return () => observer.disconnect();
  }, [element]);

  return compact;
}

export function SubPageLayout<T extends string>({ id, label, stripLabel, pane, groups, value, onChange, children }: SubPageLayoutProps<T>) {
  const [root, setRoot] = useState<HTMLDivElement | null>(null);
  const panelRef = useRef<HTMLDivElement>(null);
  const expandRef = useRef<HTMLButtonElement>(null);
  const collapseRef = useRef<HTMLButtonElement>(null);
  const pendingFocus = useRef(false);
  const narrowWindow = useStore(narrowWindowStore);
  const compact = useCompact(root) || narrowWindow;
  const [overlayOpen, setOverlayOpen] = useState(false);
  const [measuredCompact, setMeasuredCompact] = useState(compact);
  if (measuredCompact !== compact) {
    setMeasuredCompact(compact);
    setOverlayOpen(false);
  }
  const overlayShown = compact && overlayOpen;
  const collapsed = compact ? !overlayShown : pane.hidden;
  const { onHiddenChange, toggleCommand } = pane;

  const setCollapsed = useCallback(
    (next: boolean) => {
      pendingFocus.current = Boolean(document.activeElement && panelRef.current?.contains(document.activeElement));
      if (compact) {
        setOverlayOpen(!next);
      } else {
        onHiddenChange(next);
      }
    },
    [compact, onHiddenChange]
  );

  useEffect(() => {
    if (!pendingFocus.current) {
      return;
    }

    pendingFocus.current = false;
    (collapsed ? expandRef : collapseRef).current?.focus();
  }, [collapsed]);

  useEffect(() => {
    const onMenu = (event: Event) => {
      if ((event as CustomEvent<string>).detail === toggleCommand) {
        setCollapsed(!collapsed);
      }
    };
    window.addEventListener("laneforge:menu", onMenu);
    return () => window.removeEventListener("laneforge:menu", onMenu);
  }, [collapsed, setCollapsed, toggleCommand]);

  useEffect(() => {
    if (!overlayShown) {
      return;
    }

    const closeOnEscape = (event: globalThis.KeyboardEvent) => {
      if (event.key === "Escape" && !keyHandledElsewhere(event) && !document.querySelector("[role=dialog], [role=alertdialog], [role=menu]")) {
        event.preventDefault();
        setCollapsed(true);
      }
    };
    const closeOnOutsidePointer = (event: PointerEvent) => {
      const target = event.target;
      if (target instanceof Element && target.closest("[data-pane-toggle]")) {
        return;
      }

      if (target instanceof Node && !panelRef.current?.contains(target)) {
        setOverlayOpen(false);
      }
    };
    window.addEventListener("keydown", closeOnEscape);
    document.addEventListener("pointerdown", closeOnOutsidePointer);
    return () => {
      window.removeEventListener("keydown", closeOnEscape);
      document.removeEventListener("pointerdown", closeOnOutsidePointer);
    };
  }, [overlayShown, setCollapsed]);

  const select = (next: T) => {
    setOverlayOpen(false);
    onChange(next);
  };

  const strip = (
    <PaneStrip
      label={stripLabel}
      footer={
        <PaneStripButton
          ref={expandRef}
          label={pane.expandLabel}
          aria-expanded={false}
          data-pane-toggle=""
          icon={<PanelLeftOpen strokeWidth={1.8} aria-hidden="true" />}
          onClick={() => setCollapsed(false)}
        />
      }
    >
      {groups.flatMap((group, index) => [
        ...(index > 0 ? [<PaneStripSeparator key={`${group.id}-separator`} />] : []),
        ...group.items.map((item) => (
          <PaneStripButton
            key={item.id}
            label={itemName(item)}
            hint={item.count === undefined ? item.label : `${item.label} · ${item.count}`}
            icon={item.icon}
            current={item.id === value ? "page" : undefined}
            onClick={() => select(item.id)}
          />
        ))
      ])}
    </PaneStrip>
  );

  return (
    <div
      ref={setRoot}
      data-compact={compact}
      className="@container relative isolate flex min-h-0 min-w-0 flex-1 [--strip-width:var(--rail-width-compact)] [--tree-width:212px]"
    >
      <SidePane collapsed={collapsed} narrow={compact} strip={strip} panelRef={panelRef} className="flex-none">
        <nav aria-label={label} onKeyDown={handleSidebarKeyDown} className="grid min-h-0 flex-1 content-start overflow-x-hidden overflow-y-auto px-2.5 py-2.5">
          <SlidingNavList className="grid content-start gap-3">
          {groups.map((group) => (
            <div key={group.id} role="group" aria-labelledby={`${id}-group-${group.id}`} className="grid gap-0.5">
              <p id={`${id}-group-${group.id}`} className="px-2 pt-1.5 pb-1 text-[11px] font-medium text-muted-foreground">
                {group.label}
              </p>
              {group.items.map((item) => (
                <NavItem key={item.id} item={item} current={item.id === value} onSelect={() => select(item.id)} />
              ))}
            </div>
          ))}
          </SlidingNavList>
        </nav>
        <div data-slot="pane-footer" className="flex flex-none border-t border-divider px-2.5 py-2">
          <PaneStripButton
            ref={collapseRef}
            label={pane.collapseLabel}
            aria-expanded={true}
            data-pane-toggle=""
            icon={<PanelLeftClose strokeWidth={1.8} aria-hidden="true" />}
            onClick={() => setCollapsed(true)}
          />
        </div>
      </SidePane>
      <div className="min-h-0 min-w-0 flex-1 overflow-y-auto">
        <CrossFade value={value} className="mx-auto grid w-full max-w-[760px] content-start gap-8 px-8 pt-7 pb-12 @max-[600px]:px-4">
          {children}
        </CrossFade>
      </div>
    </div>
  );
}

interface SubPageHeaderProps {
  title: string;
  description?: ReactNode;
  actions?: ReactNode;
}

export function SubPageHeader({ title, description, actions }: SubPageHeaderProps) {
  return (
    <div className="flex items-start justify-between gap-4">
      <div className="grid min-w-0 gap-1">
        <h3 className="text-[15px] font-semibold">{title}</h3>
        {description && <p className="text-[12.5px] text-muted-foreground">{description}</p>}
      </div>
      {actions && <div className="flex flex-none items-center gap-2">{actions}</div>}
    </div>
  );
}

interface SubPageSectionProps {
  id: string;
  title: string;
  children: ReactNode;
}

export function SubPageSection({ id, title, children }: SubPageSectionProps) {
  return (
    <section aria-labelledby={id} className="grid gap-2.5">
      <h4 id={id} className="text-[13px] font-semibold">
        {title}
      </h4>
      {children}
    </section>
  );
}

export function RowCard({ label, children }: { label?: string; children: ReactNode }) {
  return (
    <QuietCard className="gap-0 p-0">
      <ul aria-label={label} className="m-0 grid list-none p-0">
        {children}
      </ul>
    </QuietCard>
  );
}

interface CardRowProps {
  icon?: ReactNode;
  title: ReactNode;
  description?: ReactNode;
  action?: ReactNode;
  label?: string;
}

export function CardRow({ icon, title, description, action, label }: CardRowProps) {
  return (
    <li aria-label={label} className="grid grid-cols-[auto_minmax(0,1fr)_auto] items-start gap-x-3 border-b border-divider px-4 py-3 last:border-b-0 @max-[600px]:grid-cols-[auto_minmax(0,1fr)]">
      <span className="flex h-5 items-center">{icon}</span>
      <div className="grid min-w-0 gap-1">
        <div className="min-w-0 text-[13px] font-medium [overflow-wrap:anywhere]">{title}</div>
        {description && <div className="text-[12px] text-muted-foreground [overflow-wrap:anywhere]">{description}</div>}
      </div>
      {action && <div className="flex flex-none items-center gap-2 @max-[600px]:col-start-2 @max-[600px]:mt-2">{action}</div>}
    </li>
  );
}
