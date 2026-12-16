import { useEffect, useState, type FormEvent } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { ApiError } from "../../api/apiError";
import type { AgentMode } from "../../api/types/agents";
import type { BudgetStatus } from "../../api/types/costs";
import { Field } from "../../components/Field";
import { Select } from "../../components/Select";
import { formatCost } from "../../lib/format";
import { navigate } from "../../router/useRoute";
import { createLane, loadRepositoryBranches, startAgent } from "../../state/actions";
import { useStore } from "../../state/createStore";
import { hostStore, repositoriesStore, settingsStore, uiStore } from "../../state/stores";
import { budgetLabel, worstBudget } from "../costs/costStats";
import { isValidLaneName, suggestLaneName } from "../agents/laneName";
import { modeLabels } from "../agents/modeLabels";
import { AttachButton } from "../agent/attachments/AttachButton";
import { pastedFiles } from "../agent/attachments/attachmentFiles";
import { AttachmentDropZone } from "../agent/attachments/AttachmentDropZone";
import { AttachmentTray } from "../agent/attachments/AttachmentTray";
import { useAttachments } from "../agent/attachments/useAttachments";
import { closeNewLane, lanePrefix, openLane, takenLaneNames } from "./newLane";
import { catalogAgents, useAgentCatalog } from "../agentCatalog/agentCatalogStore";
import { agentBlockReason } from "../agentCatalog/agentActionGuard";
import { BusyLabel } from "../../components/BusyLabel";

interface FieldErrors {
  repository?: string;
  laneName?: string;
  baseBranch?: string;
  prompt?: string;
  form?: string;
}

type SubmitAction = "create" | "start";

const takenMessage = "A lane with this name already exists. Choose another name.";

export function NewLaneDialog() {
  const ui = useStore(uiStore);
  const repositories = useStore(repositoriesStore);
  const settings = useStore(settingsStore);
  const host = useStore(hostStore);
  const client = host.kind === "connected" ? host.client : null;
  const open = ui.newLane !== null;
  const [repositoryId, setRepositoryId] = useState("");
  const catalog = useAgentCatalog();
  const agents = catalogAgents(catalog);
  const [agentId, setAgentId] = useState("");
  const [created, setCreated] = useState<{ repositoryId: string; name: string; id: string } | null>(null);
  const [laneName, setLaneName] = useState("");
  const [laneTouched, setLaneTouched] = useState(false);
  const [mode, setMode] = useState<AgentMode>("acceptEdits");
  const [prompt, setPrompt] = useState("");
  const [conciseResponses, setConciseResponses] = useState(false);
  const [compactCommandOutput, setCompactCommandOutput] = useState(false);
  const [errors, setErrors] = useState<FieldErrors>({});
  const [busy, setBusy] = useState<SubmitAction | null>(null);
  const [budget, setBudget] = useState<BudgetStatus | null>(null);
  const [branches, setBranches] = useState<string[]>([]);
  const [baseBranch, setBaseBranch] = useState("");
  const repository = repositories.find((candidate) => candidate.id === repositoryId);
  const attachments = useAttachments(open ? "open" : "closed");
  const hasPrompt = prompt.trim() !== "" || attachments.items.length > 0;

  useEffect(() => {
    setBudget(null);
    if (!open || !client) {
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
  }, [open, client]);

  useEffect(() => {
    if (!ui.newLane) {
      return;
    }

    const requested = ui.newLane.repositoryId;
    const known = requested && repositories.some((candidate) => candidate.id === requested) ? requested : "";
    setRepositoryId(known || (repositories.length === 1 ? repositories[0].id : ""));
    const initialPrompt = ui.newLane.prompt ?? "";
    setPrompt(initialPrompt);
    setLaneName(suggestLaneName(initialPrompt));
    setLaneTouched(false);
    setMode(settings?.defaultMode ?? "acceptEdits");
    setAgentId(settings?.preferredAgent ?? "");
    setCreated(null);
    setConciseResponses(settings?.conciseResponses ?? false);
    setCompactCommandOutput(settings?.compactCommandOutput ?? false);
    setErrors({});
  }, [ui.newLane]);

  useEffect(() => {
    const fallback = repositories.find((candidate) => candidate.id === repositoryId)?.baseBranch ?? "";
    setBaseBranch(fallback);
    setBranches(fallback ? [fallback] : []);
    if (!open || !repositoryId || !client) {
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
  }, [open, repositoryId, repositories, client]);

  const setOpen = (next: boolean) => {
    if (!next) {
      closeNewLane();
    }
  };
  const laneError =
    laneName !== "" && !isValidLaneName(laneName) ? "Use lowercase letters, digits and dashes, starting with a letter or digit." : undefined;
  const reused = created !== null && created.repositoryId === repositoryId && created.name === laneName ? created : null;
  const takenError = busy === null && !reused && repositoryId && laneName !== "" && takenLaneNames(repositoryId).has(laneName) ? takenMessage : undefined;
  const chosenAgent = agents.find((agent) => agent.agentId === agentId) ?? agents[0];
  const blocked = hasPrompt ? agentBlockReason(chosenAgent) : null;

  const reset = (attachmentsSent: boolean) => {
    if (attachmentsSent) {
      attachments.sent();
    }
    setLaneName("");
    setLaneTouched(false);
    setPrompt("");
    closeNewLane();
  };

  const submit = async (action: SubmitAction) => {
    const local: FieldErrors = {
      repository: repositoryId ? undefined : "Choose a repository.",
      laneName: laneName === "" ? "Enter a lane name." : (laneError ?? takenError),
      prompt: action === "start" && !hasPrompt ? "Write a first prompt to start an agent." : undefined
    };
    if (local.repository || local.laneName || local.prompt) {
      setErrors(local);
      return;
    }

    if (attachments.uploading || (action === "start" && blocked)) {
      return;
    }

    const customBase = baseBranch && baseBranch !== repository?.baseBranch ? baseBranch : null;
    setBusy(action);
    try {
      if (action === "create") {
        const lane = reused ?? await createLane(repositoryId, { name: laneName, ...(customBase && { baseBranch: customBase }) });
        toast.success(`Created lane ${laneName}`);
        reset(false);
        navigate({ name: "lane", repositoryId, laneId: lane.id, view: "chat", path: null });
      } else {
        const lane = reused ?? { repositoryId, name: laneName, id: (await createLane(repositoryId, { name: laneName, ...(customBase && { baseBranch: customBase }) })).id };
        setCreated(lane);
        await startAgent({
          ...(chosenAgent && { agentId: chosenAgent.agentId }),
          laneId: lane.id,
          prompt: prompt.trim(),
          mode,
          conciseResponses,
          compactCommandOutput,
          ...(attachments.readyIds.length > 0 && { attachmentIds: attachments.readyIds })
        });
        toast.success(`Agent started in lane ${laneName}`);
        reset(true);
        await openLane(repositoryId, lane.id);
      }
    } catch (error) {
      setErrors(toFieldErrors(error));
    } finally {
      setBusy(null);
    }
  };

  const onFormSubmit = (event: FormEvent) => {
    event.preventDefault();
    void submit(hasPrompt ? "start" : "create");
  };

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogContent className="sm:max-w-[680px]">
        <DialogHeader>
          <DialogTitle>New lane</DialogTitle>
          <DialogDescription>A lane is its own branch and worktree. Start an agent in it now or later.</DialogDescription>
        </DialogHeader>
        {repositories.length === 0 ? (
          <p className="text-muted-foreground">
            <Button
              type="button"
              variant="link"
              className="h-auto p-0"
              onClick={() => {
                closeNewLane();
                navigate({ name: "settings" });
              }}
            >
              Add a repository in Settings
            </Button>{" "}
            first.
          </p>
        ) : (
          <AttachmentDropZone onFiles={attachments.add}>
            <form onSubmit={onFormSubmit} noValidate className="grid gap-3">
              <div className="grid grid-cols-2 gap-3 max-[720px]:grid-cols-1">
                <Field id="new-lane-repository" label="Repository" error={errors.repository}>
                  <Select
                    id="new-lane-repository"
                    value={repositoryId}
                    aria-invalid={errors.repository ? true : undefined}
                    onChange={(event) => {
                      setRepositoryId(event.target.value);
                      setErrors((current) => ({ ...current, repository: undefined, laneName: undefined, baseBranch: undefined }));
                    }}
                  >
                    {!repositoryId && (
                      <option value="" disabled>
                        Choose a repository…
                      </option>
                    )}
                    {repositories.map((candidate) => (
                      <option key={candidate.id} value={candidate.id}>
                        {candidate.name}
                      </option>
                    ))}
                  </Select>
                </Field>
                <Field id="new-lane-base" label="Base branch" error={errors.baseBranch}>
                  <Select id="new-lane-base" value={baseBranch} onChange={(event) => {
                      setBaseBranch(event.target.value);
                      setErrors((current) => ({ ...current, baseBranch: undefined }));
                    }}>
                    {branches.map((branch) => (
                      <option key={branch} value={branch}>
                        {branch}
                      </option>
                    ))}
                  </Select>
                </Field>
                <Field
                  id="new-lane-name"
                  label="Lane name"
                  error={errors.laneName ?? laneError ?? takenError}
                  hint={
                    <>
                      Creates <code>{`${lanePrefix}${laneName || "<lane>"}`}</code> from <code>{baseBranch || repository?.baseBranch || "main"}</code>.
                    </>
                  }
                >
                  <Input
                    id="new-lane-name"
                    className="font-mono"
                    value={laneName}
                    aria-invalid={errors.laneName || laneError || takenError ? true : undefined}
                    onChange={(event) => {
                      setLaneTouched(true);
                      setLaneName(event.target.value);
                      setErrors((current) => ({ ...current, laneName: undefined, form: undefined }));
                    }}
                  />
                </Field>
              </div>
              <Field id="new-lane-prompt" label="First prompt (optional)" error={errors.prompt}>
                <Textarea
                  id="new-lane-prompt"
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
              {hasPrompt && (
                <fieldset className="m-0 grid gap-3 border-0 p-0">
                  <legend className="mb-2 text-xs text-muted-foreground">Agent</legend>
                  <div className="grid grid-cols-2 gap-3 max-[720px]:grid-cols-1">
                    <Field id="new-lane-agent" label="Agent" error={blocked ?? undefined}>
                      <Select id="new-lane-agent" value={chosenAgent?.agentId ?? ""} onChange={(event) => setAgentId(event.target.value)}>
                        {agents.map((agent) => (
                          <option key={agent.agentId} value={agent.agentId}>
                            {agent.displayName}
                          </option>
                        ))}
                      </Select>
                    </Field>
                    <Field id="new-lane-mode" label="Permission mode">
                      <Select id="new-lane-mode" value={mode} onChange={(event) => setMode(event.target.value as AgentMode)}>
                        {Object.entries(modeLabels).map(([value, label]) => (
                          <option key={value} value={value}>
                            {label}
                          </option>
                        ))}
                      </Select>
                    </Field>
                  </div>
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
                  {budget && budget.state !== "Under" && (
                    <p role="status" className="text-muted-foreground">
                      {`${budgetLabel(budget.period)}: ${formatCost(budget.spentUsd)} of your ${formatCost(budget.limitUsd)} budget is used.`}
                    </p>
                  )}
                </fieldset>
              )}
              {errors.form && (
                <p role="alert" className="text-warn">
                  {errors.form}
                </p>
              )}
              <DialogFooter>
                <Button type="button" variant="ghost" onClick={closeNewLane}>
                  Cancel
                </Button>
                <Button
                  type="button"
                  variant={hasPrompt ? "outline" : "default"}
                  disabled={busy !== null || attachments.uploading}
                  onClick={() => void submit("create")}
                >
                  <BusyLabel busy={busy === "create"} label="Create lane" busyLabel="Creating…" />
                </Button>
                <Button
                  type="button"
                  variant={hasPrompt ? "default" : "outline"}
                  disabled={busy !== null || attachments.uploading || blocked !== null}
                  title={blocked ?? undefined}
                  onClick={() => void submit("start")}
                >
                  <BusyLabel busy={busy === "start"} label="Create and start agent" busyLabel="Starting…" />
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
    return { form: "The lane could not be created. Check that the Laneforge host is running." };
  }

  switch (error.errorCode) {
    case "Lane.AlreadyExists":
      return { laneName: takenMessage };
    case "Lane.InvalidName":
      return { laneName: error.message };
    case "Repository.BaseBranchNotFound":
      return { baseBranch: error.message };
    case "Validation.Failed":
      return {
        laneName: error.fieldError("name") ?? undefined,
        prompt: error.fieldError("prompt") ?? undefined,
        baseBranch: error.fieldError("baseBranch") ?? undefined,
        form: error.fieldError("mode") ?? error.fieldError("agentId") ?? error.fieldError("laneId") ?? undefined
      };
    default:
      return { form: error.message };
  }
}
