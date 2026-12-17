import { useEffect, useState } from "react";
import { Input } from "@/components/ui/input";
import type { Editor } from "../../api/types/settings";
import { Select } from "../../components/Select";
import { useStore } from "../../state/createStore";
import { requireClient, settingsStore } from "../../state/stores";
import { SettingsRow } from "./SettingsRow";
import { persistSettings } from "./persistSettings";

type EditorSelection = { kind: "automatic" } | { kind: "detected"; id: string } | { kind: "custom" };

const automaticValue = "";
const customValue = "custom";

function selectionValue(selection: EditorSelection): string {
  return selection.kind === "detected" ? selection.id : selection.kind === "custom" ? customValue : automaticValue;
}

export function EditorSettingsRow() {
  const settings = useStore(settingsStore);
  const [editors, setEditors] = useState<Editor[] | null>(null);
  const configured = settings?.editor || null;
  const isDetected = configured !== null && (editors ?? []).some((editor) => editor.id === configured);
  const [choice, setChoice] = useState<EditorSelection>({ kind: "automatic" });
  const [command, setCommand] = useState("");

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
    if (configured === null) {
      setChoice({ kind: "automatic" });
    } else if (isDetected) {
      setChoice({ kind: "detected", id: configured });
    } else {
      setChoice({ kind: "custom" });
      setCommand(configured);
    }
  }, [configured, isDetected]);

  const select = (next: string) => {
    if (next === automaticValue) {
      setChoice({ kind: "automatic" });
      void persistSettings({ editor: "" });
    } else if (next === customValue) {
      setChoice({ kind: "custom" });
    } else {
      setChoice({ kind: "detected", id: next });
      void persistSettings({ editor: next });
    }
  };

  const commitCustom = () => {
    const next = command.trim();
    if (next && next !== configured) {
      void persistSettings({ editor: next });
    }
  };

  const first = editors?.[0]?.name;
  return (
    <SettingsRow
      label="Editor"
      htmlFor="settings-editor"
      description={
        choice.kind === "custom"
          ? "Runs this command. Use {path} for the folder or file; without it the path is appended."
          : editors === null
            ? "Looking for installed editors…"
            : first
              ? `Lane actions open files in this editor. Automatic uses ${first}.`
              : "No editor found. Choose a custom command."
      }
    >
      <Select
        id="settings-editor"
        className="w-[220px] max-[780px]:w-full"
        value={selectionValue(choice)}
        onChange={(event) => select(event.target.value)}
      >
        <option value={automaticValue}>Automatic{first ? ` (${first})` : ""}</option>
        {(editors ?? []).map((editor) => (
          <option key={editor.id} value={editor.id}>
            {editor.name}
          </option>
        ))}
        <option value={customValue}>Custom command…</option>
      </Select>
      {choice.kind === "custom" && (
        <Input
          aria-label="Custom editor command"
          value={command}
          placeholder="code --wait {path}"
          onChange={(event) => setCommand(event.target.value)}
          onBlur={commitCustom}
          className="w-64 font-mono"
        />
      )}
    </SettingsRow>
  );
}
