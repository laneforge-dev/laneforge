import { useEffect, useId, useState, type FormEvent } from "react";
import { Field } from "../Field";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { t } from "@/i18n";
import { answerFolderPath, folderPathRequestStore } from "../../lib/folderPathRequest";
import { useRetainedValue } from "../../lib/useRetainedValue";
import { useStore } from "../../state/createStore";

export function FolderPathDialog() {
  const openRequest = useStore(folderPathRequestStore);
  const request = useRetainedValue(openRequest);
  const [path, setPath] = useState("");
  const inputId = useId();

  useEffect(() => {
    if (openRequest) {
      setPath("");
    }
  }, [openRequest]);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    if (path.trim()) {
      answerFolderPath(path);
    }
  };

  return (
    <Dialog open={openRequest !== null} onOpenChange={(next) => !next && answerFolderPath(null)}>
      <DialogContent>
        <form onSubmit={submit} className="grid gap-4">
          <DialogHeader>
            <DialogTitle>{request?.title ?? ""}</DialogTitle>
            <DialogDescription className="mt-1">{t("folderPath.description")}</DialogDescription>
          </DialogHeader>
          <Field id={inputId} label={request?.prompt ?? ""}>
            <Input
              id={inputId}
              autoFocus
              value={path}
              spellCheck={false}
              autoComplete="off"
              placeholder={t("folderPath.placeholder")}
              className="font-mono"
              onChange={(event) => setPath(event.target.value)}
            />
          </Field>
          <DialogFooter>
            <Button type="button" variant="ghost" onClick={() => answerFolderPath(null)}>
              {t("common.cancel")}
            </Button>
            <Button type="submit" variant="default" disabled={path.trim() === ""}>
              {t("folderPath.submit")}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
