import { useEffect, useState, type FormEvent } from "react";
import { toast } from "sonner";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { ApiError } from "../../api/apiError";
import type { AgentMode, AgentVendor } from "../../api/types/agents";
import type { BudgetStatus } from "../../api/types/costs";
import { Field } from "../../components/Field";
import { Select } from "../../components/Select";
import { formatCost } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { loadRepositoryBranches, startAgent } from "../../state/actions";
import { useStore } from "../../state/createStore";
import { hostStore, repositoriesStore, settingsStore, uiStore } from "../../state/stores";
import { budgetLabel, worstBudget } from "../costs/costStats";
import { isValidLaneName, suggestLaneName } from "./laneName";
import { modeLabels } from "./modeLabels";
import { AttachButton } from "../agent/attachments/AttachButton";
import { pastedFiles } from "../agent/attachments/attachmentFiles";
import { AttachmentDropZone } from "../agent/attachments/AttachmentDropZone";
import { AttachmentTray } from "../agent/attachments/AttachmentTray";
import { useAttachments } from "../agent/attachments/useAttachments";

interface FieldErrors {
  repository?: string;
  laneName?: string;
  prompt?: string;
  form?: string;
}

export function NewAgentDialog() {
  const ui = useStore(uiStore);
  const repositories = useStore(repositoriesStore);
  const settings = useStore(settingsStore);
  const host = useStore(hostStore);
  const client = host.kind === "connected" ? host.client : null;
  const [repositoryId, setRepositoryId] = useState("");
  const [vendor, setVendor] = useState<AgentVendor>("ClaudeCode");
  const [laneName, setLaneName] = useState("");
  const [laneTouched, setLaneTouched] = useState(false);
  const [mode, setMode] = useState<AgentMode>("acceptEdits");
  const [prompt, setPrompt] = useState("");
  const [conciseResponses, setConciseResponses] = useState(false);
  const [compactCommandOutput, setCompactCommandOutput] = useState(false);
  const [errors, setErrors] = useState<FieldErrors>({});
  const [busy, setBusy] = useState(false);
  const [budget, setBudget] = useState<BudgetStatus | null>(null);
  const [branches, setBranches] = useState<string[]>([]);
  const [baseBranch, setBaseBranch] = useState("");
  const repository = repositories.find((candidate) => candidate.id === repositoryId);
  const attachments = useAttachments(ui.newAgentOpen ? "open" : "closed");

  useEffect(() => {
    setBudget(null);
    if (!ui.newAgentOpen || !client) {
      return;
    }

    let active = true;
    void client.getBudgets(-new Date().getTimezoneOffset()).then(
      (budgets) => active && setBudget(worstBudget(budgets)),
      () => active && setBudget(null)
    );
    return () => {
      active = false;
    };
  }, [ui.newAgentOpen, client]);

  useEffect(() => {
    if (ui.newAgentOpen) {
      setRepositoryId((current) => current || repositories[0]?.id || "");
      setMode(settings?.defaultMode ?? "acceptEdits");
      setVendor(settings?.preferredVendor ?? "ClaudeCode");
      setConciseResponses(settings?.conciseResponses ?? false);
      setCompactCommandOutput(settings?.compactCommandOutput ?? false);
      setErrors({});
    }
  }, [ui.newAgentOpen, repositories, settings]);

  useEffect(() => {
    const fallback = repositories.find((candidate) => candidate.id === repositoryId)?.baseBranch ?? "";
    setBaseBranch(fallback);
    setBranches(fallback ? [fallback] : []);
    if (!ui.newAgentOpen || !repositoryId || !client) {
      return;
    }

    let active = true;
    void loadRepositoryBranches(repositoryId).then(
      (result) => {
        if (active) {
          const names = result.branches.filter((branch) => !branch.isLane).map((branch) => branch.name);
          setBranches([result.baseBranch, ...names.filter((name) => name !== result.baseBranch)]);
          setBaseBranch(result.baseBranch);
        }
      },
      () => undefined
    );
    return () => {
      active = false;
    };
  }, [ui.newAgentOpen, repositoryId, repositories, client]);

  const setOpen = (open: boolean) => uiStore.set((current) => ({ ...current, newAgentOpen: open }));
  const laneError =
    laneName !== "" && !isValidLaneName(laneName) ? "Use lowercase letters, digits and dashes, starting with a letter or digit." : undefined;

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    const local: FieldErrors = {
      repository: repositoryId ? undefined : "Choose a repository.",
      laneName: laneName === "" ? "Enter a lane name." : laneError,
      prompt: prompt.trim() === "" && attachments.readyIds.length === 0 ? "Describe the task for the agent." : undefined
    };
    if (local.repository || local.laneName || local.prompt) {
      setErrors(local);
      return;
    }

    if (attachments.uploading) {
      return;
    }

    setBusy(true);
    try {
      const session = await startAgent({
        vendor,
        repositoryId,
        laneName,
        prompt: prompt.trim(),
        mode,
        conciseResponses,
        compactCommandOutput,
        ...(baseBranch && baseBranch !== repository?.baseBranch && { baseBranch }),
        ...(attachments.readyIds.length > 0 && { attachmentIds: attachments.readyIds })
      });
      attachments.sent();
      toast.success(`Agent started in lane ${laneName}`);
      setLaneName("");
      setLaneTouched(false);
      setPrompt("");
      setConciseResponses(false);
      setCompactCommandOutput(false);
      setOpen(false);
      navigate({ name: "agent", id: session.id });
    } catch (error) {
      setErrors(toFieldErrors(error));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Dialog open={ui.newAgentOpen} onOpenChange={setOpen}>
      <DialogContent className="sm:max-w-[680px]">
        <DialogHeader>
          <DialogTitle>New agent</DialogTitle>
          <DialogDescription>Give one agent one clear engineering outcome.</DialogDescription>
        </DialogHeader>
        {repositories.length === 0 ? (
          <p className="text-muted-foreground">
            <Button
              type="button"
              variant="link"
              className="h-auto p-0"
              onClick={() => {
                setOpen(false);
                navigate({ name: "settings" });
              }}
            >
              Add a repository in Settings
            </Button>{" "}
            first.
          </p>
        ) : (
          <AttachmentDropZone onFiles={attachments.add}>
            <form onSubmit={submit} noValidate className="grid gap-3">
              <Field id="new-agent-prompt" label="Task" error={errors.prompt}>
                <Textarea
                  id="new-agent-prompt"
                  value={prompt}
                  placeholder="Describe the outcome you want, the constraints, and how to verify it"
                  aria-invalid={errors.prompt ? true : undefined}
                  onChange={(event) => {
                    setPrompt(event.target.value);
                    setErrors((current) => ({ ...current, prompt: undefined, form: undefined, ...(!laneTouched && { laneName: undefined }) }));
                    if (!laneTouched) {
                      setLaneName(suggestLaneName(event.target.value));
                    }
                  }}
                  onPaste={(event) => {
                    const files = pastedFiles(event);
                    if (files.length > 0) {
                      event.preventDefault();
                      attachments.add(files);
                      setErrors((current) => ({ ...current, prompt: undefined }));
                    }
                  }}
                />
              </Field>
              <div className="-mt-1 flex flex-wrap items-start gap-2">
                <AttachButton
                  onFiles={(files) => {
                    attachments.add(files);
                    setErrors((current) => ({ ...current, prompt: undefined }));
                  }}
                />
                <AttachmentTray items={attachments.items} onRemove={attachments.remove} />
              </div>
              <div className="grid grid-cols-2 gap-3 max-[720px]:grid-cols-1">
                <Field id="new-agent-vendor" label="Agent">
                  <Select id="new-agent-vendor" value={vendor} onChange={(event) => setVendor(event.target.value as AgentVendor)}>
                    <option value="ClaudeCode">Claude Code</option>
                    <option value="Codex">Codex</option>
                  </Select>
                </Field>
                <Field id="new-agent-repository" label="Repository" error={errors.repository}>
                  <Select id="new-agent-repository" value={repositoryId} onChange={(event) => {
                      setRepositoryId(event.target.value);
                      setErrors((current) => ({ ...current, repository: undefined }));
                    }}>
                    {repositories.map((candidate) => (
                      <option key={candidate.id} value={candidate.id}>
                        {candidate.name}
                      </option>
                    ))}
                  </Select>
                </Field>
                <Field id="new-agent-base" label="Base branch">
                  <Select id="new-agent-base" value={baseBranch} onChange={(event) => setBaseBranch(event.target.value)}>
                    {branches.map((branch) => (
                      <option key={branch} value={branch}>
                        {branch}
                      </option>
                    ))}
                  </Select>
                </Field>
                <Field id="new-agent-lane" label="Lane name" error={errors.laneName ?? laneError}>
                  <Input
                    id="new-agent-lane"
                    className="font-mono"
                    value={laneName}
                    aria-invalid={errors.laneName || laneError ? true : undefined}
                    onChange={(event) => {
                      setLaneTouched(true);
                      setLaneName(event.target.value);
                      setErrors((current) => ({ ...current, laneName: undefined, form: undefined }));
                    }}
                  />
                </Field>
                <Field id="new-agent-mode" label="Permission mode">
                  <Select id="new-agent-mode" value={mode} onChange={(event) => setMode(event.target.value as AgentMode)}>
                    {Object.entries(modeLabels).map(([value, label]) => (
                      <option key={value} value={value}>
                        {label}
                      </option>
                    ))}
                  </Select>
                </Field>
              </div>
              <div className="flex items-center justify-between gap-4 rounded-[var(--r-md)] border border-line bg-raised p-4">
                <div className="grid gap-1">
                  <strong>Worktree isolation</strong>
                  <p className="text-muted-foreground">
                    Creates <code>{laneName ? `lf/${laneName}` : "lf/<lane>"}</code> from <code>{baseBranch || repository?.baseBranch || "main"}</code>.
                  </p>
                </div>
                <Badge>Always on</Badge>
              </div>
              <fieldset className="m-0 grid gap-2 border-0 p-0">
                <legend className="mb-2 text-xs text-muted-foreground">Optimizations</legend>
                <label className="flex items-start gap-2">
                  <input
                    type="checkbox"
                    checked={conciseResponses}
                    onChange={(event) => setConciseResponses(event.target.checked)}
                    className="mt-1 accent-[var(--accent)]"
                  />
                  <span>
                    Concise responses <small className="text-muted-foreground">Cuts routine narration while keeping technical detail.</small>
                  </span>
                </label>
                <label className="flex items-start gap-2">
                  <input
                    type="checkbox"
                    checked={compactCommandOutput}
                    onChange={(event) => setCompactCommandOutput(event.target.checked)}
                    className="mt-1 accent-[var(--accent)]"
                  />
                  <span>
                    Compact command output <small className="text-muted-foreground">Uses rtk when available; otherwise commands run normally.</small>
                  </span>
                </label>
              </fieldset>
              {budget && budget.state !== "Under" && (
                <p role="status" className="text-muted-foreground">
                  {`${budgetLabel(budget.period)}: ${formatCost(budget.spentUsd)} of your ${formatCost(budget.limitUsd)} budget is used.`}
                </p>
              )}
              {errors.form && (
                <p role="alert" className="text-warn">
                  {errors.form}
                </p>
              )}
              <DialogFooter>
                <Button type="button" variant="ghost" onClick={() => setOpen(false)}>
                  Cancel
                </Button>
                <Button type="submit" variant="default" disabled={busy || attachments.uploading}>
                  {busy ? "Starting…" : "Start agent"}
                </Button>
              </DialogFooter>
            </form>
          </AttachmentDropZone>
        )}
      </DialogContent>
    </Dialog>
  );
}

function toFieldErrors(error: unknown): FieldErrors {
  if (!(error instanceof ApiError)) {
    return { form: "The agent could not be started. Check that the Laneforge host is running." };
  }

  switch (error.errorCode) {
    case "Lane.AlreadyExists":
      return { laneName: "A lane with this name already exists. Choose another name." };
    case "Lane.InvalidName":
      return { laneName: error.message };
    case "Validation.Failed":
      return {
        laneName: error.fieldError("LaneName") ?? undefined,
        prompt: error.fieldError("Prompt") ?? undefined,
        repository: error.fieldError("RepositoryId") ?? undefined,
        form: error.fieldError("Mode") ?? undefined
      };
    default:
      return { form: error.message };
  }
}
