import { useState } from "react";
import { InlineCode } from "@/components/Code";
import { FolderPlus, FolderSearch, Trash2 } from "lucide-react";
import type { Repository } from "../../api/types/repositories";
import { EmptyState } from "@/components/EmptyState";
import { HeaderAction } from "@/components/HeaderAction";
import { t } from "@/i18n";
import { RemoveRepositoryDialog } from "../../components/repositories/RemoveRepositoryDialog";
import { useStore } from "../../state/createStore";
import { repositoriesStore } from "../../state/stores";
import { SettingsRow } from "@/components/settings/SettingsRow";
import { addRepositoryFromPicker } from "../../domain/repositories/addRepository";
import { scanFolderFromPicker } from "../../domain/repositories/scanFolder";
import { commandKeys } from "@/components/keyboard/shortcutKeys";
import { IconAction } from "@/components/IconAction";
import { RowCard } from "./ToolCard";
import { PathText } from "@/components/PathText";

export function RepositoryActions() {
  return (
    <div className="flex items-center gap-2">
      <HeaderAction label={t("settings.repositories.scan")} icon={<FolderSearch aria-hidden="true" />} keys={commandKeys("scan-folder")?.keys} onClick={() => void scanFolderFromPicker()} />
      <HeaderAction primary label={t("settings.repositories.add")} icon={<FolderPlus aria-hidden="true" />} keys={commandKeys("add-repository")?.keys} onClick={() => void addRepositoryFromPicker()} />
    </div>
  );
}

export function RepositorySettings() {
  const repositories = useStore(repositoriesStore);
  const [pending, setPending] = useState<Repository | null>(null);

  if (repositories.length === 0) {
    return (
      <EmptyState
        title={t("settings.repositories.empty")}
        body={t("settings.repositories.emptyBody")}
        className="min-h-[calc(100vh-var(--page-header-height)-12rem)] content-center"
      />
    );
  }

  return (
    <RowCard>
      {repositories.map((repository) => (
        <SettingsRow key={repository.id} label={repository.name} description={<PathText path={repository.path} fullPath={repository.path} />}>
          <InlineCode>{repository.baseBranch}</InlineCode>
          <IconAction label={t("settings.repositories.removeNamed", { repository: repository.name })} onClick={() => setPending(repository)}>
            <Trash2 aria-hidden="true" />
          </IconAction>
        </SettingsRow>
      ))}
      <RemoveRepositoryDialog repository={pending} onClose={() => setPending(null)} />
    </RowCard>
  );
}
