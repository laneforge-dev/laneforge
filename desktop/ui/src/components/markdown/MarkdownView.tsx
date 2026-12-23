import { createContext, useContext, type ComponentPropsWithoutRef, type ReactNode } from "react";
import { Chip } from "@/components/Chip";
import { EmptyState } from "@/components/EmptyState";
import type { Components, ExtraProps } from "react-markdown";
import { ImageIcon, Paperclip } from "lucide-react";
import { toast } from "sonner";
import { MarkdownText } from "@/components/MarkdownText";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import { LinkButton } from "@/components/ui/link-button";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import { checklistIndexAtLine, isChecklistItemChecked } from "../../domain/tasks/checklist";
import { attachmentIdOf, downloadTaskAttachment, listAttachments, renderableMarkdown, useAttachmentPreview } from "../../domain/tasks/taskAttachments";
import { taskProblem } from "../../domain/tasks/taskStore";
import { withKeptBlankLines } from "./markdownEditing";

interface MarkdownViewProps {
  text: string;
  taskId?: string;
  onCheck?: (index: number, checked: boolean) => void;
  className?: string;
  emptyText?: string;
  mirror?: boolean;
}

const checklistClass =
  "[&_.contains-task-list]:list-none [&_.contains-task-list]:!pl-0 [&_.task-list-item]:flex [&_.task-list-item]:items-start [&_.task-list-item]:gap-2 [&_.task-list-item:has([data-state=checked])]:text-muted-foreground";

const mirrorClass = "[&_.markdown]:!leading-relaxed [&_.markdown_*]:!leading-[inherit] [&_p]:!my-0 [&_p]:whitespace-pre-wrap [&_:is(ul,ol,pre,blockquote,h1,h2,h3,h4,h5,h6,hr)]:!my-0";

const ChecklistItemIndex = createContext(-1);

interface ChecklistBoxProps {
  text: string;
  onCheck?: (index: number, checked: boolean) => void;
}

function ChecklistBox({ text, onCheck }: ChecklistBoxProps) {
  const index = useContext(ChecklistItemIndex);
  if (index < 0) {
    return null;
  }

  return (
    <Checkbox
      checked={isChecklistItemChecked(text, index)}
      disabled={!onCheck}
      aria-label={t("tasks.markdown.checklistItem", { number: index + 1 })}
      className="mt-[3px]"
      onClick={(event) => event.stopPropagation()}
      onDoubleClick={(event) => event.stopPropagation()}
      onCheckedChange={(next) => onCheck?.(index, next === true)}
    />
  );
}

function AttachmentImage({ taskId, id, alt }: { taskId?: string; id: string | null; alt: string }) {
  const preview = useAttachmentPreview(taskId, id);
  if (preview) {
    return <img src={preview} alt={alt} className="my-1 block max-h-72 max-w-full rounded-md" />;
  }

  return (
    <span className="my-1 flex h-24 max-w-md items-center justify-center gap-2 rounded-md bg-raised/60 text-[12px] text-muted-foreground">
      <ImageIcon className="size-3.5" aria-hidden="true" />
      {alt || t("tasks.markdown.image")}
    </span>
  );
}

const chipButtonClass = "inline-flex h-6 min-h-6 items-center gap-1.5 rounded-md bg-raised px-2 align-middle text-xs font-normal text-text";

function AttachmentLink({ taskId, id, name, children }: { taskId?: string; id: string; name: string; children: ReactNode }) {
  if (!taskId) {
    return (
      <Chip className="align-middle" icon={<Paperclip className="size-3 text-muted-foreground" aria-hidden="true" />}>
        {children}
      </Chip>
    );
  }

  return (
    <Button
      size="xs"
      variant="ghost"
      className={chipButtonClass}
      aria-label={t("tasks.detail.openAttachment", { name })}
      onDoubleClick={(event) => event.stopPropagation()}
      onClick={(event) => {
        event.stopPropagation();
        void downloadTaskAttachment(taskId, { id, name }).catch((error: unknown) => toast.error(taskProblem(error, t("tasks.toast.unknown"))));
      }}
    >
      <Paperclip className="size-3 text-muted-foreground" aria-hidden="true" />
      {children}
    </Button>
  );
}

export function MarkdownView({ text, taskId, onCheck, className, emptyText, mirror = false }: MarkdownViewProps) {
  const components: Components = {
    li: ({ node, children, className: itemClass }: ComponentPropsWithoutRef<"li"> & ExtraProps) => (
      <li className={itemClass}>
        <ChecklistItemIndex.Provider value={checklistIndexAtLine(text, node?.position?.start.line ?? 0)}>{children}</ChecklistItemIndex.Provider>
      </li>
    ),
    img: ({ src, alt }: ComponentPropsWithoutRef<"img"> & ExtraProps) => <AttachmentImage taskId={taskId} id={attachmentIdOf(typeof src === "string" ? src : undefined)} alt={alt ?? ""} />,
    a: ({ href, children }: ComponentPropsWithoutRef<"a"> & ExtraProps) => {
      const attachmentId = attachmentIdOf(href);
      if (attachmentId) {
        return <AttachmentLink taskId={taskId} id={attachmentId} name={listAttachments(text).find((candidate) => candidate.id === attachmentId)?.name ?? ""}>{children}</AttachmentLink>;
      }

      if (href && /^https:\/\//.test(href)) {
        return (
          <LinkButton href={href} className="h-auto align-baseline text-[length:inherit] underline decoration-text/40 underline-offset-2" onDoubleClick={(event) => event.stopPropagation()}>
            {children}
          </LinkButton>
        );
      }

      return (
        <span className="underline decoration-text/40 underline-offset-2" title={href}>
          {children}
        </span>
      );
    },
    input: ({ type }: ComponentPropsWithoutRef<"input"> & ExtraProps) => (type === "checkbox" ? <ChecklistBox text={text} onCheck={onCheck} /> : null)
  };

  if (!text.trim()) {
    return <EmptyState size="sm" className={className} title={emptyText ?? t("tasks.markdown.empty")} />;
  }

  return (
    <div className={cn(checklistClass, mirror && mirrorClass, className)}>
      <MarkdownText text={renderableMarkdown(mirror ? withKeptBlankLines(text) : text)} components={components} />
    </div>
  );
}
