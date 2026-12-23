import { useEffect, useState, type KeyboardEvent } from "react";
import { Input } from "@/components/ui/input";
import type { Editor } from "../../api/types/settings";
import { t } from "@/i18n";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { useStore } from "../../state/createStore";
import { requireClient, settingsStore } from "../../state/stores";
import { SettingsRow } from "@/components/settings/SettingsRow";
import { settingsSelectClass } from "@/components/settings/settingsControl";
import { persistSettings } from "./persistSettings";
import { ChangedMark, useDraftChange } from "./settingsDrafts";

type EditorSelection = { kind: "automatic" } | { kind: "detected"; id: string } | { kind: "custom" };

const automaticValue = "__automatic__";
const customValue = "custom";
const pathToken = "{path}";

function selectionValue(selection: EditorSelection): string {
  return selection.kind === "detected" ? selection.id : selection.kind === "custom" ? customValue : automaticValue;
}

function validEditorCommand(command: string): boolean {
  const trimmed = command.trim();
  return trimmed !== "" && !/[\r\n]/.test(trimmed) && trimmed.length <= 500;
}

export function EditorSettingsRow() {
  const settings = useStore(settingsStore);
  const [editors, setEditors] = useState<Editor[] | null>(null);
  const configured = settings?.editor || null;
  const isDetected = configured !== null && (editors ?? []).some((editor) => editor.id === configured);
  const [choice, setChoice] = useState<EditorSelection>({ kind: "automatic" });
  const [command, setCommand] = useState("");
  const [error, setError] = useState<string | null>(null);
  const ready = settings !== null && editors !== null;

  const saveEditor = async (editor: string) => {
    const result = await persistSettings({ editor });
    setError(result.errors.editor ?? null);
  };

  useEffect(() => {
    let current = true;
    requireClient()
      .getEditors()
      .then((response) => current && setEditors(response.editors))
      .catch(() => current && setEditors([]));
    return () => {
      current = false;
    };
  }, []);

  useEffect(() => {
    if (editors === null) {
      return;
    }

    if (configured === null) {
      setChoice({ kind: "automatic" });
    } else if (isDetected) {
      setChoice({ kind: "detected", id: configured });
    } else {
      setChoice({ kind: "custom" });
      setCommand(configured);
    }
  }, [configured, isDetected, editors]);

  const select = (next: string) => {
    setError(null);
    if (next === automaticValue) {
      setChoice({ kind: "automatic" });
      void saveEditor("");
    } else if (next === customValue) {
      setChoice({ kind: "custom" });
    } else {
      setChoice({ kind: "detected", id: next });
      void saveEditor(next);
    }
  };

  const commitCustom = (explicit: boolean) => {
    const next = command.trim();
    if (next === (configured ?? "") || (next === "" && !explicit)) {
      setError(null);
      return;
    }

    if (!validEditorCommand(next)) {
      setError(t("settings.editor.invalidCommand"));
      return;
    }

    setError(null);
    void saveEditor(next);
  };

  const onKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.key === "Enter") {
      event.preventDefault();
      commitCustom(true);
    } else if (event.key === "Escape") {
      setCommand(configured && !isDetected ? configured : "");
      setError(null);
    }
  };

  const commandChanged = choice.kind === "custom" && command.trim() !== (configured ?? "");
  useDraftChange("editor-command", commandChanged);

  const first = editors?.[0]?.name;
  return (
    <SettingsRow
      label={t("settings.editor.label")}
      htmlFor="settings-editor"
      error={error}
      info={t("settings.editor.info")}
      description={choice.kind !== "custom" && editors === null ? t("settings.editor.looking") : undefined}
      warning={choice.kind !== "custom" && editors !== null && !first ? t("settings.editor.none") : undefined}
    >
      <Select disabled={!ready} value={ready ? selectionValue(choice) : ""} onValueChange={select}>
        <SelectTrigger id="settings-editor" className={settingsSelectClass}>
          <SelectValue placeholder={t("settings.editor.loading")} />
        </SelectTrigger>
        <SelectContent>
          <SelectItem value={automaticValue}>
            {first ? t("settings.editor.automaticNamed", { editor: first }) : t("settings.editor.automatic")}
          </SelectItem>
          {(editors ?? []).map((editor) => (
            <SelectItem key={editor.id} value={editor.id}>
              {editor.name}
            </SelectItem>
          ))}
          <SelectItem value={customValue}>{t("settings.editor.custom")}</SelectItem>
        </SelectContent>
      </Select>
      {choice.kind === "custom" && <ChangedMark changed={commandChanged} />}
      {choice.kind === "custom" && (
        <span className="grid basis-full justify-items-end gap-1 max-[780px]:justify-items-start">
          <Input
            aria-label={t("settings.editor.customLabel")}
            aria-invalid={error ? true : undefined}
            aria-describedby={error ? "settings-editor-error settings-editor-custom-hint" : "settings-editor-custom-hint"}
            value={command}
            placeholder={t("settings.editor.customPlaceholder", { path: pathToken })}
            onChange={(event) => setCommand(event.target.value)}
            onBlur={() => commitCustom(false)}
            onKeyDown={onKeyDown}
            className={`${settingsSelectClass} font-mono`}
          />
          <small id="settings-editor-custom-hint" className="max-w-60 text-right text-muted-foreground max-[780px]:text-left">
            {t("settings.editor.customHint", { path: pathToken })}
          </small>
        </span>
      )}
    </SettingsRow>
  );
}
