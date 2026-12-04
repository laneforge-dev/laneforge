import { useState } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import type { AgentSession, AgentVerification } from "../../api/types/agents";
import { Field } from "../../components/Field";
import { requireClient } from "../../state/stores";

interface CreatePullRequestButtonProps {
  session: AgentSession;
  changedFiles?: number | null;
  additions?: number;
  deletions?: number;
  verification?: AgentVerification | null;
}

export function CreatePullRequestButton({ session, changedFiles = null, additions = 0, deletions = 0, verification = null }: CreatePullRequestButtonProps) {
  const [open, setOpen] = useState(false);
  const [title, setTitle] = useState(session.title ?? "");
  const [body, setBody] = useState("");
  const [creating, setCreating] = useState(false);

  const create = async () => {
    setCreating(true);
    try {
      const result = await requireClient().createPullRequest(session.id, { title: title.trim(), body, confirmed: true });
      setOpen(false);
      toast.success("Pull request created", { description: result.url });
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "The pull request could not be created.");
    } finally {
      setCreating(false);
    }
  };

  return (
    <>
      <Button onClick={() => setOpen(true)}>Create PR…</Button>
      <Dialog open={open} onOpenChange={(next) => !creating && setOpen(next)}>
        <DialogContent showCloseButton={false}>
          <DialogHeader>
            <DialogTitle>Create pull request</DialogTitle>
            <DialogDescription className="mt-1">
              Publish this lane for review without merging it. Laneforge pushes the committed branch, then opens the pull request.
            </DialogDescription>
          </DialogHeader>
          <div className="grid gap-3">
            <Field id="pull-request-title" label="Title">
              <Input
                id="pull-request-title"
                value={title}
                maxLength={256}
                onChange={(event) => setTitle(event.target.value)}
                disabled={creating}
              />
            </Field>
            <Field id="pull-request-body" label="Summary">
              <Textarea
                id="pull-request-body"
                value={body}
                maxLength={65536}
                onChange={(event) => setBody(event.target.value)}
                disabled={creating}
              />
            </Field>
            {changedFiles !== null && (
              <div className="rounded-[var(--r-md)] border border-line bg-raised p-4">
                <strong>
                  {changedFiles} {changedFiles === 1 ? "file" : "files"} changed
                </strong>
                <p className="text-muted-foreground">
                  {(additions > 0 || deletions > 0) && (
                    <>
                      <span className="text-good">+{additions}</span> <span className="text-warn">−{deletions}</span> ·{" "}
                    </>
                  )}
                  {verification ? (verification.passed ? "tests passed" : "last check failed") : "no checks recorded"}
                  {changedFiles === 0 ? " · nothing to publish yet" : " · uncommitted changes block the pull request"}
                </p>
              </div>
            )}
          </div>
          <DialogFooter>
            <Button variant="ghost" onClick={() => setOpen(false)} disabled={creating}>
              Cancel
            </Button>
            <Button variant="default" onClick={() => void create()} disabled={creating || title.trim().length === 0 || changedFiles === 0}>
              {creating ? "Creating…" : "Create PR"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}
