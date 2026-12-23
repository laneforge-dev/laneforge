import { useEffect, useRef, useState } from "react";
import { subPageNavItemClass } from "@/components/shell/SubPageLayout";
import { Button } from "@/components/ui/button";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { CrossFade, SlidingNavList } from "@/components/motion";
import { EmptyState } from "@/components/EmptyState";
import { SearchField } from "@/components/SearchField";
import { useFlipList } from "@/lib/motion";
import { StatusIcon } from "@/components/StatusIcon";
import { Hint } from "@/components/Hint";
import { Topbar } from "@/components/shell/Topbar";
import { TwoPanePage } from "@/components/shell/TwoPanePage";
import { PaneStrip, PaneStripButton, PaneStripSeparator } from "@/components/shell/PaneStrip";
import { PaneSearchFlyout } from "@/components/shell/PaneSearchFlyout";
import { focusPaneSearch, usePane } from "@/components/shell/paneContext";
import { t } from "@/i18n";
import { useStore } from "../../state/createStore";
import { agentSettingsShownStore, requestedSettingsTabStore, settingsRoute } from "../../domain/settings/settingsNavigation";
import { useAgentCatalog } from "../../domain/agentCatalog/agentCatalogStore";
import { goBack, navigationStore } from "../../router/navigationService";
import { replaceRoute, useRoute } from "../../router/useRoute";
import { agentProblems, gitHubProblem, gitProblem } from "./agentProblems";
import { DraftRegistryProvider, SettingsPageScope, useSettingsDrafts } from "./settingsDrafts";
import { pageForTab, type SettingsPageId } from "./settingsPageIds";
import { groupTitles, sectionMatches, settingsPages, type SettingsGroupId, type SettingsPageDefinition } from "./settingsPages";

export { openSettings, type SettingsTab } from "../../domain/settings/settingsNavigation";

const groups: SettingsGroupId[] = ["workspace", "agents", "preferences"];

function leave() {
  if (navigationStore.get().index > 0) {
    goBack();
  } else {
    replaceRoute({ name: "home" });
  }
}

function useIssues(): Partial<Record<SettingsPageId, string[]>> {
  const catalog = useAgentCatalog();
  const agents = catalog.catalog?.agents ?? [];
  const tools = catalog.catalog?.tools ?? null;
  return {
    agents: agents.flatMap((agent) => agentProblems(agent).map((problem) => `${agent.displayName}: ${problem.title}`)),
    tools: tools ? [gitProblem(tools), gitHubProblem(tools)].filter((problem): problem is string => problem !== null) : []
  };
}

interface NavItemProps {
  page: SettingsPageDefinition;
  current: boolean;
  changed: boolean;
  issues: string[];
  onSelect: () => void;
}

function NavItem({ page, current, changed, issues, onSelect }: NavItemProps) {
  const title = t(page.title);
  const notes = [changed && t("settings.nav.unsaved"), issues.length > 0 && t("settings.nav.issues", { count: issues.length })].filter(Boolean).join(", ");
  const notesId = `settings-nav-${page.id}-notes`;
  return (
    <>
      <Button
        variant="ghost"
        aria-describedby={notes ? notesId : undefined}
        aria-current={current ? "page" : undefined}
        onClick={onSelect}
        className={subPageNavItemClass}
      >
        <page.icon aria-hidden="true" />
        <span className="min-w-0 flex-1 truncate">{title}</span>
        {changed && (
          <Hint label={t("settings.nav.unsaved")} side="right">
            <span aria-hidden="true" data-unsaved-dot="" className="-m-1 flex-none p-1">
              <span className="block size-1.5 rounded-full bg-text" />
            </span>
          </Hint>
        )}
        {issues.length > 0 && (
          <Tooltip>
            <TooltipTrigger asChild>
              <span aria-hidden="true" className="flex flex-none items-center gap-1 text-[11.5px] text-text tabular-nums">
                <StatusIcon tone="warning" />
                {issues.length}
              </span>
            </TooltipTrigger>
            <TooltipContent side="right" className="grid max-w-[280px] gap-0.5">
              {issues.map((issue) => (
                <span key={issue}>{issue}</span>
              ))}
            </TooltipContent>
          </Tooltip>
        )}
      </Button>
      {notes && (
        <span id={notesId} hidden>
          {[notes, ...issues].join(". ")}
        </span>
      )}
    </>
  );
}

function overlayOpen(): boolean {
  return document.querySelector("[role=dialog],[role=alertdialog],[role=menu],[role=listbox]") !== null;
}

function SettingsSearch({ query, onQuery }: { query: string; onQuery: (value: string) => void }) {
  const { expand } = usePane();

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      const target = event.target as HTMLElement | null;
      const typing = target instanceof HTMLInputElement || target instanceof HTMLTextAreaElement || target?.isContentEditable;
      if (event.defaultPrevented || overlayOpen()) {
        return;
      }

      if (event.key === "/" && !typing && !event.metaKey && !event.ctrlKey && !event.altKey) {
        event.preventDefault();
        expand(focusPaneSearch);
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [expand]);

  return <SearchField value={query} onChange={onQuery} label={t("settings.search.label")} placeholder={t("settings.search.placeholder")} className="w-full" primary />;
}

interface SettingsStripProps {
  active: SettingsPageId | null;
  query: string;
  onQuery: (value: string) => void;
  onSelect: (page: SettingsPageId) => void;
}

function SettingsStrip({ active, query, onQuery, onSelect }: SettingsStripProps) {
  return (
    <PaneStrip label={t("settings.strip")}>
      <PaneSearchFlyout label={t("settings.search.label")}>
        <SearchField value={query} onChange={onQuery} label={t("settings.search.label")} placeholder={t("settings.search.placeholder")} className="w-full" />
      </PaneSearchFlyout>
      <PaneStripSeparator />
      {groups.flatMap((group) =>
        settingsPages
          .filter((page) => page.group === group)
          .map((page) => (
            <PaneStripButton
              key={page.id}
              label={t(page.title)}
              icon={<page.icon strokeWidth={1.8} aria-hidden="true" />}
              current={page.id === active ? "page" : undefined}
              onClick={() => onSelect(page.id)}
            />
          ))
      )}
    </PaneStrip>
  );
}

interface SettingsPageProps {
  page: SettingsPageDefinition;
  query: string;
  active: boolean;
}

function SettingsPage({ page, query, active }: SettingsPageProps) {
  const searching = query.trim() !== "";
  const found = page.sections.filter((section) => sectionMatches(page, section, query));
  const shown = searching ? found.length > 0 : active;
  const headingId = `settings-page-${page.id}`;

  if (!shown) {
    return null;
  }

  return (
    <section aria-labelledby={searching ? headingId : undefined} aria-label={searching ? undefined : t(page.title)} className="grid gap-6">
      {searching ? (
        <h2 id={headingId} data-flip-key={`${page.id}-heading`} className="text-[12px] font-medium text-muted-foreground">
          {t("settings.search.pageLabel", { group: t(groupTitles[page.group]), page: t(page.title) })}
        </h2>
      ) : null}
      <SettingsPageScope page={page.id}>
        {page.sections.map((section) => (
          <div key={section.id} data-flip-key={`${page.id}/${section.id}`} hidden={searching && !found.includes(section)} className="grid gap-2.5">
            {section.title && (
              <div className="grid gap-0.5">
                <h3 className="text-[13px] font-semibold">{t(section.title)}</h3>
                {section.description && <p className="text-[12px] text-muted-foreground">{t(section.description)}</p>}
              </div>
            )}
            {section.body()}
          </div>
        ))}
      </SettingsPageScope>
    </section>
  );
}

export function SettingsView() {
  const requestedTab = useStore(requestedSettingsTabStore);
  const route = useRoute();
  const routePage: SettingsPageId = route.name === "settings" ? (route.page ?? "general") : "general";
  const [active, setActive] = useState<SettingsPageId>(() => (requestedTab ? pageForTab(requestedTab) : routePage));
  const [query, setQuery] = useState("");
  const { registry, changedPages } = useSettingsDrafts();
  const issues = useIssues();
  const searching = query.trim() !== "";
  const anyMatch = settingsPages.some((page) => page.sections.some((section) => sectionMatches(page, section, query)));
  const results = useRef<HTMLDivElement>(null);
  useFlipList(results, searching ? query.trim() : null);

  useEffect(() => {
    if (requestedTab) {
      setActive(pageForTab(requestedTab));
      setQuery("");
      requestedSettingsTabStore.set(null);
    }
  }, [requestedTab]);

  const shownRoutePage = useRef(routePage);
  useEffect(() => {
    if (route.name === "settings" && shownRoutePage.current !== routePage) {
      shownRoutePage.current = routePage;
      setActive(routePage);
    }
  }, [route.name, routePage]);

  useEffect(() => {
    agentSettingsShownStore.set(!searching && active === "agents");
  }, [active, searching]);

  useEffect(() => () => agentSettingsShownStore.set(false), []);

  const activePage = settingsPages.find((page) => page.id === active) ?? settingsPages[0];
  const select = (page: SettingsPageId) => {
    setQuery("");
    setActive(page);
    shownRoutePage.current = page;
    replaceRoute(settingsRoute(page));
  };

  return (
    <DraftRegistryProvider registry={registry}>
      <section aria-label={t("settings.title")} className="h-full min-h-0 min-w-0">
        <TwoPanePage
          label={t("settings.sections")}
          scrollKey="settings"
          header={<SettingsSearch query={query} onQuery={setQuery} />}
          strip={<SettingsStrip active={searching ? null : active} query={query} onQuery={setQuery} onSelect={select} />}
          tree={
            <SlidingNavList className="grid gap-3">
              {groups.map((group) => (
                <div key={group} role="group" aria-labelledby={`settings-group-${group}`} className="grid gap-0.5">
                  <p id={`settings-group-${group}`} className="px-2 pt-1.5 pb-1 text-[11px] font-medium text-muted-foreground">
                    {t(groupTitles[group])}
                  </p>
                  {settingsPages
                    .filter((page) => page.group === group)
                    .map((page) => (
                      <NavItem
                        key={page.id}
                        page={page}
                        current={!searching && page.id === active}
                        changed={changedPages.has(page.id)}
                        issues={issues[page.id] ?? []}
                        onSelect={() => select(page.id)}
                      />
                    ))}
                </div>
              ))}
            </SlidingNavList>
          }
        >
          <Topbar
            onBack={navigationStore.get().index > 0 ? undefined : leave}
            backLabel={t("settings.back")}
            title={searching ? t("settings.title") : t(activePage.title)}
            subtitle={searching || !activePage.description ? undefined : t(activePage.description)}
          >
            {!searching && activePage.aside?.()}
          </Topbar>
          <div tabIndex={0} aria-label={t("settings.content")} className="min-h-0 min-w-0 flex-1 overflow-y-auto outline-none focus-ring-inset">
            <CrossFade value={searching ? null : active}>
            <div ref={results} className="mx-auto grid w-full max-w-[720px] content-start gap-10 px-8 pt-8 pb-12 max-[720px]:px-4">
              {settingsPages.map((page) => (
                <SettingsPage key={page.id} page={page} query={query} active={page.id === active} />
              ))}
              {searching && !anyMatch && (
                <EmptyState
                  title={t("settings.search.empty", { query: query.trim() })}
                  body={t("settings.search.emptyBody")}
                  action={
                    <Button size="sm" onClick={() => setQuery("")}>
                      {t("common.clearSearch")}
                    </Button>
                  }
                />
              )}
            </div>
            </CrossFade>
          </div>
        </TwoPanePage>
      </section>
    </DraftRegistryProvider>
  );
}
