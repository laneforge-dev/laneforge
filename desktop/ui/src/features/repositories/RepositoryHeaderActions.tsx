import { FolderGit2, FolderPlus, FolderSearch, Import } from "lucide-react";
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import { ariaKeyShortcuts } from "@/lib/keys";
import { t } from "@/i18n";
import { openImportSessions } from "../../domain/repositories/importSessions";
import { addRepositoryFromPicker } from "../../domain/repositories/addRepository";
import { scanFolderFromPicker } from "../../domain/repositories/scanFolder";
import { commandKeys } from "../../components/keyboard/shortcutKeys";
import { HeaderAction, HeaderButton, ShortcutHint } from "../../components/HeaderAction";
import { Hint } from "../../components/Hint";

export function RepositoryHeaderActions({ addPrimary = false }: { addPrimary?: boolean }) {
  const addLabel = t("repositories.tree.addRepository");
  const addKeys = commandKeys("add-repository")?.keys;
  const scanKeys = commandKeys("scan-folder")?.keys;
  return (
    <>
      <HeaderAction label={t("repositories.tree.importSessions")} icon={<Import aria-hidden="true" />} keys={commandKeys("import-sessions")?.keys} onClick={() => openImportSessions()} />
      <DropdownMenu>
        <Hint label={addLabel} keys={addKeys}>
          <DropdownMenuTrigger asChild>
            <HeaderButton primary={addPrimary} aria-label={addLabel} aria-haspopup="menu" aria-keyshortcuts={addKeys ? ariaKeyShortcuts(addKeys) : undefined}>
              <FolderPlus aria-hidden="true" />
            </HeaderButton>
          </DropdownMenuTrigger>
        </Hint>
        <DropdownMenuContent align="end">
          <DropdownMenuItem onSelect={() => void addRepositoryFromPicker()}>
            <FolderGit2 />
            {t("repositories.tree.chooseRepository")}
            {addKeys && <span className="ml-auto"><ShortcutHint keys={addKeys} /></span>}
          </DropdownMenuItem>
          <DropdownMenuItem onSelect={() => void scanFolderFromPicker()}>
            <FolderSearch />
            {t("repositories.tree.scanFolder")}
            {scanKeys && <span className="ml-auto"><ShortcutHint keys={scanKeys} /></span>}
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>
    </>
  );
}
