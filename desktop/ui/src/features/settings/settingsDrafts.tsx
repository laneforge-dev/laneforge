import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from "react";
import { t } from "@/i18n";
import type { SettingsPageId } from "./settingsPageIds";

interface DraftRegistry {
  report: (id: string, page: SettingsPageId, changed: boolean) => void;
}

const RegistryContext = createContext<DraftRegistry>({ report: () => undefined });
const PageContext = createContext<SettingsPageId>("general");

export function useSettingsDrafts() {
  const [changed, setChanged] = useState<Record<string, SettingsPageId>>({});

  const report = useCallback((id: string, page: SettingsPageId, isChanged: boolean) => {
    setChanged((current) => {
      if (isChanged === (current[id] === page)) {
        return current;
      }
      const next = { ...current };
      if (isChanged) {
        next[id] = page;
      } else {
        delete next[id];
      }
      return next;
    });
  }, []);

  const changedPages = useMemo(() => new Set(Object.values(changed)), [changed]);
  const registry = useMemo(() => ({ report }), [report]);
  return { registry, changedPages };
}

export function DraftRegistryProvider({ registry, children }: { registry: DraftRegistry; children: ReactNode }) {
  return <RegistryContext.Provider value={registry}>{children}</RegistryContext.Provider>;
}

export function SettingsPageScope({ page, children }: { page: SettingsPageId; children: ReactNode }) {
  return <PageContext.Provider value={page}>{children}</PageContext.Provider>;
}

export function useDraftChange(id: string, changed: boolean) {
  const { report } = useContext(RegistryContext);
  const page = useContext(PageContext);

  useEffect(() => {
    report(id, page, changed);
  }, [report, id, page, changed]);

  useEffect(() => () => report(id, page, false), [report, id, page]);
}

export function ChangedMark({ changed }: { changed: boolean }) {
  return changed ? <span role="img" aria-label={t("settings.unsavedChange")} className="size-1.5 flex-none rounded-full bg-text" /> : null;
}
