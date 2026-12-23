import { useEffect, useState, type FormEvent } from "react";
import { GitBranch } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { t } from "@/i18n";
import { closeRenameLane, renameLaneStore, submitLaneName } from "../../domain/lanes/renameLane";
import { useStore } from "../../state/createStore";

const inputId = "rename-lane-name";

export function RenameLaneDialog() {
  const request = useStore(renameLaneStore);
  const [name, setName] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (!request) {
      return;
    }
    setName(request.name);
    setError(null);
    setBusy(false);
  }, [request]);

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (!request || busy) {
      return;
    }

    setBusy(true);
    const result = await submitLaneName(request.repositoryId, request.laneId, request.name, name);
    setBusy(false);
    if (result.kind === "renamed" || result.kind === "unchanged") {
      closeRenameLane();
      return;
    }

    setError(result.message);
  };

  return (
    <Dialog open={request !== null} onOpenChange={(open) => !open && !busy && closeRenameLane()}>
      <DialogContent className="sm:max-w-[440px]" onFocusOutside={(event) => event.preventDefault()}>
        <form onSubmit={(event) => void submit(event)} noValidate className="grid gap-4">
          <DialogHeader>
            <DialogTitle>{t("repositories.rename.title")}</DialogTitle>
            <DialogDescription className="mt-1">{t("repositories.rename.description")}</DialogDescription>
          </DialogHeader>
          <div className="grid gap-1.5">
            <label htmlFor={inputId} className="text-[12px] font-medium text-muted-foreground">
              {t("repositories.newLane.name")}
            </label>
            <Input
              id={inputId}
              value={name}
              autoFocus
              autoComplete="off"
              spellCheck={false}
              aria-invalid={error ? true : undefined}
              aria-describedby={error ? "rename-lane-error" : undefined}
              onFocus={(event) => event.currentTarget.select()}
              onChange={(event) => {
                setName(event.target.value);
                setError(null);
              }}
            />
            {error && (
              <p id="rename-lane-error" role="alert" className="m-0 text-xs text-destructive">
                {error}
              </p>
            )}
            {request?.branch && (
              <p className="m-0 flex min-w-0 items-center gap-1 text-[11.5px] text-muted-foreground">
                <GitBranch className="size-3.5 shrink-0" aria-hidden="true" />
                <span className="min-w-0 truncate font-mono">{request.branch}</span>
                <span className="shrink-0">{t("repositories.rename.branchKept")}</span>
              </p>
            )}
          </div>
          <DialogFooter>
            <Button type="button" variant="ghost" onClick={closeRenameLane} disabled={busy}>
              {t("common.cancel")}
            </Button>
            <Button type="submit" variant="default" loading={busy} loadingLabel={t("repositories.rename.saving")}>
              {t("repositories.rename.save")}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
