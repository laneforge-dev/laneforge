import { useState, type FormEvent } from "react";
import { FolderOpen } from "lucide-react";
import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { t } from "@/i18n";
import { checkAgent } from "../../domain/agentCatalog/agentCatalogStore";
import { persistAgentPath } from "./persistSettings";
import { pickFile } from "./pickFile";
import { IconAction } from "@/components/IconAction";

type Choice = "automatic" | "custom";

interface ExecutableDialogProps {
  agent: AgentCatalogEntry;
  configured: string | null;
  onClose: () => void;
}

function ExecutableForm({ agent, configured, onClose }: ExecutableDialogProps) {
  const [choice, setChoice] = useState<Choice>(configured ? "custom" : "automatic");
  const [path, setPath] = useState(configured ?? "");
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const detected = agent.readiness.executablePath;
  const name = agent.displayName;
  const next = choice === "automatic" ? null : path.trim() || null;
  const missingPath = choice === "custom" && next === null;

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (missingPath) {
      setError(t("settings.executable.pathRequired"));
      return;
    }

    if (next === configured) {
      onClose();
      return;
    }

    setSaving(true);
    const result = await persistAgentPath(agent.agentId, next);
    setSaving(false);
    const message = result.errors["agents[0].executablePath"] ?? result.errors["agents[0].agentId"] ?? null;
    setError(message);
    if (result.saved) {
      void checkAgent(agent.agentId).catch(() => undefined);
      onClose();
    }
  };

  const browse = async () => {
    const picked = await pickFile(t("settings.executable.pickerTitle", { executable: name }));
    if (picked) {
      setChoice("custom");
      setPath(picked);
      setError(null);
    }
  };

  const inputId = `executable-${agent.agentId}`;
  const errorId = `${inputId}-error`;

  return (
    <form onSubmit={(event) => void submit(event)} className="grid gap-4">
      <DialogHeader>
        <DialogTitle>{t("settings.executable.dialogTitle", { executable: name })}</DialogTitle>
        <DialogDescription>{t("settings.executable.dialogDescription", { executable: name })}</DialogDescription>
      </DialogHeader>
      <RadioGroup value={choice} onValueChange={(value) => setChoice(value as Choice)} className="gap-1">
        <label className="flex cursor-pointer items-start gap-2.5 rounded-md py-1.5">
          <RadioGroupItem value="automatic" aria-label={t("settings.executable.automaticOption")} />
          <span className="grid min-w-0 gap-0.5">
            <span className="text-[13px]">{t("settings.executable.automaticOption")}</span>
            {!configured && (
              <span className="text-[12px] text-muted-foreground [overflow-wrap:anywhere]">
                {detected ? <span className="font-mono">{detected}</span> : t("settings.executable.notFound", { executable: name })}
              </span>
            )}
          </span>
        </label>
        <label className="flex cursor-pointer items-start gap-2.5 rounded-md py-1.5">
          <RadioGroupItem value="custom" aria-label={t("settings.executable.customOption")} />
          <span className="text-[13px]">{t("settings.executable.customOption")}</span>
        </label>
      </RadioGroup>
      <div className="grid gap-1.5">
        <div className="flex items-center gap-2">
          <Input
            id={inputId}
            aria-label={t("settings.executable.pathLabel", { executable: name })}
            aria-invalid={error ? true : undefined}
            aria-describedby={error ? errorId : undefined}
            value={path}
            placeholder={t("settings.executable.placeholder")}
            spellCheck={false}
            className="flex-1 font-mono text-xs"
            onFocus={() => setChoice("custom")}
            onChange={(event) => {
              setPath(event.target.value);
              setChoice("custom");
              setError(null);
            }}
          />
          <IconAction type="button" label={t("settings.executable.browse")} size="icon" outlined onClick={() => void browse()}>
            <FolderOpen aria-hidden="true" />
          </IconAction>
        </div>
        {error && (
          <p id={errorId} role="alert" className="text-xs text-destructive">
            {error}
          </p>
        )}
      </div>
      <DialogFooter>
        <Button type="button" variant="ghost" onClick={onClose}>
          {t("common.cancel")}
        </Button>
        <Button type="submit" variant="default" loading={saving} loadingLabel={t("settings.executable.saving")}>
          {t("settings.executable.use")}
        </Button>
      </DialogFooter>
    </form>
  );
}

export function ExecutableDialog({ agent, configured, open, onClose }: ExecutableDialogProps & { open: boolean }) {
  return (
    <Dialog open={open} onOpenChange={(next) => !next && onClose()}>
      <DialogContent className="sm:max-w-[520px]">{open && <ExecutableForm agent={agent} configured={configured} onClose={onClose} />}</DialogContent>
    </Dialog>
  );
}
