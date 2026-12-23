import { Fragment, type ReactNode } from "react";
import { DisplayText, t, type MessageKey, type MessageValues } from "@/i18n";
import type { LaneGitStatus } from "../../../api/types/laneGit";
import type { Lane } from "../../../api/types/radar";
import { StatusIcon, type StatusTone } from "../../../components/StatusIcon";
import { InlineCode } from "../../../components/Code";
import { laneBaseConflict } from "../../../domain/radar/baseConflicts";
import { PlainMono } from "./PlainMono";

export const behindBaseCode = "LaneGit.BehindBase";

export interface UpdateConflict {
  files: string[];
  resolvePrompt: string | null;
}

export type MergeReadiness =
  | { kind: "behind"; count: number }
  | { kind: "upToDate" }
  | { kind: "conflict"; files: string[]; resolvePrompt: string | null }
  | { kind: "blocked" };

function isBehindBase(status: LaneGitStatus): boolean {
  return status.behindBase > 0 || status.localMergeBlocker?.code === behindBaseCode;
}

export function mergeReadiness({
  status,
  radarLane,
  updateConflict,
  updated,
  blocked
}: {
  status: LaneGitStatus;
  radarLane: Lane | null | undefined;
  updateConflict: UpdateConflict | null;
  updated: boolean;
  blocked: boolean;
}): MergeReadiness {
  if (updateConflict) {
    return { kind: "conflict", files: updateConflict.files, resolvePrompt: updateConflict.resolvePrompt };
  }

  if (updated) {
    return { kind: "upToDate" };
  }

  if (isBehindBase(status)) {
    const conflict = laneBaseConflict(radarLane);
    return conflict ? { kind: "conflict", files: conflict.files, resolvePrompt: null } : { kind: "behind", count: Math.max(status.behindBase, 1) };
  }

  return blocked ? { kind: "blocked" } : { kind: "upToDate" };
}

const marker = "\u2063";
const markerPattern = new RegExp(`${marker}(\\d+)${marker}`);

function Mono({ children }: { children: ReactNode }) {
  return <InlineCode className="[overflow-wrap:anywhere]">{children}</InlineCode>;
}

export function MonoMessage({ id, values = {}, mono }: { id: MessageKey; values?: MessageValues; mono: Record<string, string> }) {
  const nodes: ReactNode[] = [];
  const tokens: MessageValues = {};
  for (const [name, text] of Object.entries(mono)) {
    tokens[name] = `${marker}${nodes.push(<PlainMono>{text}</PlainMono>) - 1}${marker}`;
  }
  const pieces = t(id, { ...values, ...tokens }).split(markerPattern);
  return (
    <>
      {pieces.map((piece, index) => (
        <Fragment key={index}>{index % 2 === 1 ? nodes[Number(piece)] : piece}</Fragment>
      ))}
    </>
  );
}

const shownFiles = 3;

function Note({ tone, children }: { tone: StatusTone; children: ReactNode }) {
  return (
    <div role="status" data-merge-note={tone} className="flex min-w-0 items-start gap-2.5 rounded-lg bg-raised/60 px-3.5 py-3 text-[13px] text-text">
      <StatusIcon tone={tone} className="mt-0.5" />
      <div className="grid min-w-0 gap-1">{children}</div>
    </div>
  );
}

export function MergeReadinessNote({
  readiness,
  status,
  lane,
  resolver
}: {
  readiness: MergeReadiness;
  status: LaneGitStatus;
  lane: string;
  resolver: string | null;
}) {
  const base = status.baseBranch;
  switch (readiness.kind) {
    case "behind":
      return (
        <Note tone="warning">
          <p>
            <MonoMessage id="repositories.git.merge.behind" values={{ count: readiness.count }} mono={{ lane, base }} />
          </p>
          <p className="text-muted-foreground">{t("repositories.git.merge.behindHint")}</p>
        </Note>
      );
    case "upToDate":
      return (
        <Note tone="success">
          <p>
            <MonoMessage id="repositories.git.merge.upToDate" mono={{ base }} />
          </p>
        </Note>
      );
    case "conflict": {
      const hidden = readiness.files.length - shownFiles;
      return (
        <Note tone="error">
          <p>
            <MonoMessage id="repositories.git.merge.conflicts" values={{ count: readiness.files.length }} mono={{ base }} />
          </p>
          <ul aria-label={t("repositories.git.merge.conflictFiles")} className="m-0 grid list-none gap-0.5 p-0">
            {readiness.files.slice(0, shownFiles).map((file) => (
              <li key={file} className="min-w-0">
                <Mono>{file}</Mono>
              </li>
            ))}
            {hidden > 0 && <li className="text-muted-foreground">{t("repositories.git.merge.moreFiles", { count: hidden })}</li>}
          </ul>
          {resolver && <p className="text-muted-foreground">{resolver}</p>}
        </Note>
      );
    }
    case "blocked":
      return status.localMergeBlocker ? (
        <Note tone="warning">
          <p>
            <DisplayText value={status.localMergeBlocker} />
          </p>
        </Note>
      ) : null;
  }
}
