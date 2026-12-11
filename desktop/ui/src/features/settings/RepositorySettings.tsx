import { useState } from "react";
import type { Repository } from "../../api/types/repositories";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { RemoveRepositoryDialog } from "./RemoveRepositoryDialog";
import { useStore } from "../../state/createStore";
import { repositoriesStore } from "../../state/stores";
import { SettingsRow } from "./SettingsRow";
import { SettingsSection } from "./SettingsSection";
import { addRepositoryFromPicker } from "./addRepository";
import { scanFolderFromPicker } from "../repositories/scanFolder";

export function RepositorySettings() {
  const repositories = useStore(repositoriesStore);
  const [pending, setPending] = useState<Repository | null>(null);

  const addButton = (
    <div className="flex flex-wrap items-center justify-center gap-2">
      <Button variant="outline" onClick={() => void scanFolderFromPicker()}>
        Scan a folder…
      </Button>
      <Button onClick={() => void addRepositoryFromPicker()}>Add repository</Button>
    </div>
  );

  return (
    <SettingsSection
      id="settings-repositories"
      title="Workspace"
      description="Repositories Laneforge watches and maps."
      action={repositories.length > 0 ? addButton : undefined}
    >
      {repositories.length === 0 ? (
        <div className="flex flex-col items-center gap-3 px-4 py-8 text-center">
          <p className="text-muted-foreground">No repositories yet.</p>
          {addButton}
        </div>
      ) : (
        repositories.map((repository) => (
          <SettingsRow
            key={repository.id}
            label={repository.name}
            description={<span className="font-mono">{repository.path}</span>}
          >
            <code className="text-xs text-muted-foreground">{repository.baseBranch}</code>
            <Badge variant="good">Watching</Badge>
            <Button variant="ghost" onClick={() => setPending(repository)}>
              Remove
            </Button>
          </SettingsRow>
        ))
      )}
      <RemoveRepositoryDialog repository={pending} onClose={() => setPending(null)} />
    </SettingsSection>
  );
}
