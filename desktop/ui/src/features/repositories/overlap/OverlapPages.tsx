import type { ReactNode } from "react";
import { ChevronDown, ChevronRight, FileDiff, GitCompareArrows, ListTree } from "lucide-react";
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import { Button } from "@/components/ui/button";
import { IconAction } from "@/components/IconAction";
import { DisplayText, t } from "@/i18n";
import { EmptyState } from "@/components/EmptyState";
import { StatusIcon, type StatusTone } from "@/components/StatusIcon";
import { CardRow, RowCard, SubPageHeader, SubPageSection } from "@/components/shell/SubPageLayout";
import { laneRoute, type OverlapPage } from "../../../router/route";
import { navigate } from "../../../router/useRoute";
import { DeleteLaneButton } from "../lanes/DeleteLaneButton";
import { fileReason } from "./fileReason";
import { mergeAdvice, type MergeAdvice } from "./mergeAdvice";
import { diffLane, type LanePair, type OverlapFile, type OverlapKind, type OverlapLaneRef, type OverlapReport, type UncheckedLane } from "../../../domain/radar/overlapReport";
import { LaneName } from "../../../components/lanes/LaneName";
import { Mono, monoList, RichMessage } from "./RichMessage";

const shownFiles = 3;

function PairDiffMenu({ repositoryId, pair }: { repositoryId: string; pair: LanePair }) {
  const path = pair.files[0].path;
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button size="sm" variant="outline">
          <GitCompareArrows aria-hidden="true" />
          {t("overlap.pair.compare")}
          <ChevronDown aria-hidden="true" />
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        {[pair.first, pair.second].map((lane) => (
          <DropdownMenuItem key={lane.id} onSelect={() => navigate(laneRoute(repositoryId, lane.id, "diff", path))}>
            <FileDiff aria-hidden="true" />
            {t("overlap.pair.openIn", { lane: lane.label, path })}
          </DropdownMenuItem>
        ))}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}

function openDiff(repositoryId: string, lanes: OverlapLaneRef[], path: string) {
  navigate(laneRoute(repositoryId, diffLane(lanes).id, "diff", path));
}

const kindTone: Record<OverlapKind, StatusTone> = { conflict: "error", shared: "warning" };

interface KpiCardProps {
  tone: StatusTone;
  label: string;
  count: number;
  onOpen?: () => void;
}

function KpiCard({ tone, label, count, onOpen }: KpiCardProps) {
  const content = (
    <>
      <span aria-hidden="true" className="flex h-full min-w-0 flex-col justify-between gap-1">
        <span className="flex items-center gap-2 text-[12px] text-muted-foreground">
          <StatusIcon tone={tone} />
          {label}
          {onOpen && <ChevronRight className="ml-auto size-3.5" />}
        </span>
        <span className="grid gap-1">
          <strong className="text-2xl font-semibold tracking-[-.03em] tabular-nums">{count}</strong>
          <span className="text-[12px] text-muted-foreground">{t("overlap.kpi.pairs", { count })}</span>
        </span>
      </span>
      {onOpen && <span className="sr-only">{t("overlap.kpi.open", { label, count })}</span>}
    </>
  );
  const className = "grid min-w-0 rounded-lg border border-transparent bg-raised/60 p-4 text-left";
  return onOpen ? (
    <Button
      variant="ghost"
      onClick={onOpen}
      className={`${className} h-auto items-stretch justify-stretch whitespace-normal font-normal text-text hover:bg-raised`}
    >
      {content}
    </Button>
  ) : (
    <div role="group" aria-label={t("overlap.kpi.open", { label, count })} className={className}>
      {content}
    </div>
  );
}

function AdviceText({ advice }: { advice: MergeAdvice }) {
  switch (advice.kind) {
    case "noLanes":
      return <RichMessage id="overlap.advice.noLanes" />;
    case "anyOrder":
      return <RichMessage id="overlap.advice.anyOrder" values={{ count: advice.count }} />;
    case "mergeFirst":
      return <RichMessage id="overlap.advice.mergeFirst" parts={{ first: <Mono>{advice.first}</Mono>, second: <Mono>{advice.second}</Mono> }} />;
    case "commitCheckoutFirst":
      return <RichMessage id="overlap.advice.checkoutFirst" parts={{ lane: <Mono>{advice.lane}</Mono> }} />;
    case "usuallyClean":
      return <RichMessage id="overlap.advice.usuallyClean" parts={{ first: <Mono>{advice.first}</Mono>, second: <Mono>{advice.second}</Mono> }} />;
    case "anyTime":
      return <RichMessage id="overlap.advice.anyTime" values={{ count: advice.lanes.length }} parts={{ lanes: advice.lanes.map((name) => <span key={name} className="font-medium text-text">{name}</span>) }} />;
  }
}

function adviceTone(advice: MergeAdvice): StatusTone {
  switch (advice.kind) {
    case "mergeFirst":
    case "commitCheckoutFirst":
      return "error";
    case "usuallyClean":
      return "warning";
    case "noLanes":
      return "info";
    default:
      return "success";
  }
}

interface OverviewPageProps {
  repositoryId: string;
  report: OverlapReport;
  subtitle: string;
  checkAgain: ReactNode;
  onSelect: (page: OverlapPage) => void;
}

export function OverviewPage({ report, subtitle, checkAgain, onSelect }: OverviewPageProps) {
  const advice = mergeAdvice(report);
  return (
    <>
      <SubPageHeader title={t("overlap.overview.title")} description={subtitle} actions={checkAgain} />
      <div role="group" aria-label={t("overlap.kpi.label")} className="grid grid-cols-3 gap-3 @max-[600px]:grid-cols-1">
        <KpiCard tone="error" label={t("overlap.conflicts.title")} count={report.conflicts.length} onOpen={() => onSelect("conflicts")} />
        <KpiCard tone="warning" label={t("overlap.shared.title")} count={report.shared.length} onOpen={() => onSelect("shared")} />
        <KpiCard tone="success" label={t("overlap.kpi.clear")} count={report.clearPairs} />
      </div>
      <SubPageSection id="overlap-advice" title={t("overlap.advice.title")}>
        <RowCard label={t("overlap.advice.title")}>
          {advice.map((line, index) => (
            <li key={index} className="flex items-start gap-3 border-b border-divider px-4 py-3 text-[13px] leading-relaxed last:border-b-0">
              <span className="flex h-[1lh] items-center">
                <StatusIcon tone={adviceTone(line)} />
              </span>
              <span className="min-w-0 [overflow-wrap:anywhere]">
                <AdviceText advice={line} />
              </span>
            </li>
          ))}
        </RowCard>
      </SubPageSection>
      {report.unchecked.length > 0 && (
        <SubPageSection id="overlap-unchecked-note" title={t("overlap.overview.attention")}>
          <RowCard>
            <CardRow
              icon={<StatusIcon tone="error" />}
              title={t("overlap.overview.uncheckedTitle", { count: report.unchecked.length })}
              description={t("overlap.overview.uncheckedBody")}
              action={
                <IconAction label={t("overlap.overview.uncheckedAction")} size="icon-sm" onClick={() => onSelect("unchecked")}>
                  <ListTree aria-hidden="true" />
                </IconAction>
              }
            />
          </RowCard>
        </SubPageSection>
      )}
    </>
  );
}

function FileReasonText({ file }: { file: OverlapFile }) {
  const reason = fileReason(file);
  return <RichMessage id={reason.key} values={{ start: reason.start, end: reason.end }} parts={{ path: <Mono>{file.path}</Mono> }} />;
}

function MoreFiles({ count }: { count: number }) {
  return count > 0 ? <span>{t("overlap.pair.moreFiles", { count })}</span> : null;
}

function PairDescription({ pair }: { pair: LanePair }) {
  if (pair.kind === "shared") {
    const paths = pair.files.slice(0, shownFiles).map((file) => file.path);
    return (
      <span>
        <RichMessage id="overlap.shared.files" values={{ count: paths.length }} parts={{ files: monoList(paths) }} />{" "}
        <MoreFiles count={pair.files.length - paths.length} />
      </span>
    );
  }
  const files = pair.files.filter((file) => file.kind === "conflict");
  return (
    <span className="grid gap-0.5">
      {files.slice(0, shownFiles).map((file) => (
        <span key={file.path}>
          <FileReasonText file={file} />
        </span>
      ))}
      <MoreFiles count={pair.files.length - Math.min(files.length, shownFiles)} />
    </span>
  );
}

interface PairsPageProps {
  kind: OverlapKind;
  repositoryId: string;
  pairs: LanePair[];
}

export function PairsPage({ kind, repositoryId, pairs }: PairsPageProps) {
  const conflict = kind === "conflict";
  return (
    <>
      <SubPageHeader
        title={t(conflict ? "overlap.conflicts.title" : "overlap.shared.title")}
        description={t(conflict ? "overlap.conflicts.description" : "overlap.shared.description")}
      />
      {pairs.length === 0 ? (
        <EmptyState
          title={t(conflict ? "overlap.conflicts.emptyTitle" : "overlap.shared.emptyTitle")}
          body={t(conflict ? "overlap.conflicts.emptyBody" : "overlap.shared.emptyBody")}
        />
      ) : (
        <RowCard label={t(conflict ? "overlap.conflicts.title" : "overlap.shared.title")}>
          {pairs.map((pair) => (
            <CardRow
              key={pair.key}
              label={t("overlap.pair.label", { first: pair.first.label, second: pair.second.label })}
              icon={<StatusIcon tone={kindTone[kind]} />}
              title={<RichMessage id="overlap.pair.title" parts={{ first: <span className="font-medium text-text">{pair.first.label}</span>, second: <span className="font-medium text-text">{pair.second.label}</span> }} />}
              description={<PairDescription pair={pair} />}
              action={<PairDiffMenu repositoryId={repositoryId} pair={pair} />}
            />
          ))}
        </RowCard>
      )}
    </>
  );
}

interface FilesPageProps {
  repositoryId: string;
  files: OverlapFile[];
}

export function FilesPage({ repositoryId, files }: FilesPageProps) {
  return (
    <>
      <SubPageHeader title={t("overlap.files.title")} description={t("overlap.files.description")} />
      {files.length === 0 ? (
        <EmptyState title={t("overlap.files.emptyTitle")} body={t("overlap.files.emptyBody")} />
      ) : (
        <RowCard label={t("overlap.files.title")}>
          {files.map((file) => (
            <CardRow
              key={file.path}
              label={file.path}
              icon={<StatusIcon tone={kindTone[file.kind]} />}
              title={<Mono>{file.path}</Mono>}
              description={t(file.kind === "conflict" ? "overlap.files.sameLines" : "overlap.files.differentPlaces", {
                lanes: file.lanes.map((lane) => lane.label).join(", ")
              })}
              action={
                <IconAction label={t("overlap.files.openDiff")} size="icon-sm" onClick={() => openDiff(repositoryId, file.lanes, file.path)}>
                  <FileDiff aria-hidden="true" />
                </IconAction>
              }
            />
          ))}
        </RowCard>
      )}
    </>
  );
}

interface UncheckedPageProps {
  repositoryId: string;
  unchecked: UncheckedLane[];
  baseBranch: string;
}

export function UncheckedPage({ repositoryId, unchecked, baseBranch }: UncheckedPageProps) {
  return (
    <>
      <SubPageHeader title={t("overlap.unchecked.title")} description={t("overlap.unchecked.description")} />
      {unchecked.length === 0 ? (
        <EmptyState title={t("overlap.unchecked.emptyTitle")} body={t("overlap.unchecked.emptyBody", { branch: baseBranch })} />
      ) : (
        <RowCard label={t("overlap.unchecked.title")}>
          {unchecked.map(({ lane, error }) => (
            <CardRow
              key={lane.id}
              label={lane.label}
              icon={<StatusIcon tone="error" />}
              title={<LaneName name={lane.label} branch={lane.isMain ? null : lane.lane.branch} className="font-medium" />}
              description={<DisplayText value={error} />}
              action={<DeleteLaneButton repositoryId={repositoryId} lane={lane} />}
            />
          ))}
        </RowCard>
      )}
    </>
  );
}
