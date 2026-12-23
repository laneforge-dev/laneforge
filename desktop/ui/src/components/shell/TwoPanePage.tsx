import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { PageTransition, SlidingIndicator, SlidingIndicatorScope, useSlidingIndicator } from "@/components/motion";
import { TopbarSlotContext } from "./TopbarSlot";
import { navActiveAttribute } from "./shellItem";
import { SidePane } from "./SidePane";
import { focusPaneSearch, PaneContext, type PaneControls, type PaneReveal } from "./paneContext";
import { handleSidebarKeyDown } from "./sidebarKeyboard";
import { expandPane, hideNarrowPane, narrowWindowStore, togglePane, usePaneHidden } from "../../state/sidebar";
import { useStore } from "../../state/createStore";
import { keyHandledElsewhere } from "../../lib/overlays";

interface TwoPanePageProps {
  label: string;
  scrollKey: string;
  header?: ReactNode;
  footer?: ReactNode;
  strip?: ReactNode;
  tree: ReactNode;
  children: ReactNode;
}

const treeScrollPositions = new Map<string, number>();

export function TwoPanePage({ label, scrollKey, header, footer, strip, tree, children }: TwoPanePageProps) {
  const treeRef = useRef<HTMLElement>(null);
  const panelRef = useRef<HTMLDivElement>(null);
  const pendingReveal = useRef<PaneReveal | null>(null);
  const [slot, setSlot] = useState<HTMLDivElement | null>(null);
  const collapsed = usePaneHidden();
  const narrow = useStore(narrowWindowStore);
  const overlay = narrow && !collapsed;
  const activeRow = useSlidingIndicator(treeRef, { activeSelector: `[${navActiveAttribute}]`, selectionAttribute: navActiveAttribute });

  useLayoutEffect(hideNarrowPane, []);

  useEffect(() => {
    if (!overlay) {
      return;
    }

    const closeOnEscape = (event: globalThis.KeyboardEvent) => {
      if (event.key === "Escape" && !keyHandledElsewhere(event) && !document.querySelector("[role=dialog], [role=alertdialog], [role=menu]")) {
        event.preventDefault();
        togglePane();
      }
    };
    const closeOnNavigation = () => hideNarrowPane();
    window.addEventListener("keydown", closeOnEscape);
    window.addEventListener("hashchange", closeOnNavigation);
    return () => {
      window.removeEventListener("keydown", closeOnEscape);
      window.removeEventListener("hashchange", closeOnNavigation);
    };
  }, [overlay]);

  useLayoutEffect(() => {
    if (treeRef.current) {
      treeRef.current.scrollTop = treeScrollPositions.get(scrollKey) ?? 0;
    }
  }, [scrollKey]);

  useEffect(() => {
    const reveal = pendingReveal.current;
    if (!collapsed && reveal && panelRef.current) {
      pendingReveal.current = null;
      reveal(panelRef.current);
    }
  }, [collapsed]);

  const [searchOpen, setSearchOpen] = useState(false);
  const rootRef = useRef<HTMLDivElement>(null);
  const expand = useCallback(
    (reveal?: PaneReveal) => {
      if (collapsed && reveal === focusPaneSearch && rootRef.current?.querySelector("[data-pane-search-trigger]")) {
        setSearchOpen(true);
        return;
      }

      if (!collapsed) {
        if (reveal && panelRef.current) {
          reveal(panelRef.current);
        }
        return;
      }

      pendingReveal.current = reveal ?? null;
      expandPane();
    },
    [collapsed]
  );
  const controls = useMemo<PaneControls>(() => ({ collapsed, expand, searchOpen: collapsed && searchOpen, setSearchOpen }), [collapsed, expand, searchOpen]);

  return (
    <PaneContext.Provider value={controls}>
      <div
        ref={rootRef}
        data-pane-hidden={collapsed}
        data-pane-overlay={overlay}
        className="relative grid h-full min-h-0 grid-cols-[auto_minmax(0,1fr)] grid-rows-[auto_minmax(0,1fr)] [--strip-width:var(--rail-width-compact)] [--tree-width:232px] max-[720px]:[--tree-width:212px]"
      >
        <PageTransition ref={setSlot} name="header" data-slot="two-pane-topbar" className="col-span-full min-w-0" />
        <SidePane collapsed={collapsed} narrow={narrow} strip={strip} panelRef={panelRef} className="col-start-1 row-start-2">
          {header && (
            <div data-slot="pane-header" className="grid flex-none grid-cols-[minmax(0,1fr)] content-center gap-2 px-2.5 pt-2.5">
              {header}
            </div>
          )}
          <nav
            ref={treeRef}
            aria-label={label}
            onKeyDown={handleSidebarKeyDown}
            onScroll={(event) => treeScrollPositions.set(scrollKey, event.currentTarget.scrollTop)}
            className="relative grid min-h-0 flex-1 content-start gap-0.5 overflow-x-hidden overflow-y-auto px-2.5 py-2.5"
          >
            <SlidingIndicator state={activeRow} variant="pill" className="rounded-md bg-raised" />
            <SlidingIndicatorScope>{tree}</SlidingIndicatorScope>
          </nav>
          {footer && <div className="flex-none border-t border-divider px-2.5 py-2">{footer}</div>}
        </SidePane>
        <PageTransition className="col-start-2 row-start-2 flex min-h-0 min-w-0 flex-col">
          <TopbarSlotContext.Provider value={{ element: slot }}>{children}</TopbarSlotContext.Provider>
        </PageTransition>
      </div>
    </PaneContext.Provider>
  );
}
