import { EmptyState } from "../../../components/EmptyState";

export function MediaPreviewMessage({ text }: { text: string }) {
  return (
    <div role="note" className="grid size-full place-items-center">
      <EmptyState size="sm" title={text} />
    </div>
  );
}
