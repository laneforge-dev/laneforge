import { useRef, useState, type DragEvent, type ReactNode } from "react";
import { Paperclip } from "lucide-react";
import { cn } from "@/lib/utils";
import { carriesFiles } from "./attachmentFiles";

interface AttachmentDropZoneProps {
  onFiles?: (files: File[]) => void;
  className?: string;
  children: ReactNode;
}

export function AttachmentDropZone({ onFiles, className, children }: AttachmentDropZoneProps) {
  const [over, setOver] = useState(false);
  const depth = useRef(0);

  const onDragEnter = (event: DragEvent) => {
    if (!onFiles || !carriesFiles(event)) {
      return;
    }

    event.preventDefault();
    depth.current += 1;
    setOver(true);
  };

  const onDragOver = (event: DragEvent) => {
    if (onFiles && carriesFiles(event)) {
      event.preventDefault();
      event.dataTransfer.dropEffect = "copy";
    }
  };

  const onDragLeave = (event: DragEvent) => {
    if (!onFiles || !carriesFiles(event)) {
      return;
    }

    depth.current = Math.max(0, depth.current - 1);
    if (depth.current === 0) {
      setOver(false);
    }
  };

  const onDrop = (event: DragEvent) => {
    if (!onFiles || !carriesFiles(event)) {
      return;
    }

    event.preventDefault();
    depth.current = 0;
    setOver(false);
    const files = Array.from(event.dataTransfer.files);
    if (files.length > 0) {
      onFiles(files);
    }
  };

  return (
    <div
      className={cn("relative", className)}
      onDragEnter={onDragEnter}
      onDragOver={onDragOver}
      onDragLeave={onDragLeave}
      onDrop={onDrop}
    >
      {children}
      {over && (
        <div
          role="status"
          className="pointer-events-none absolute inset-2 z-20 grid place-items-center rounded-[var(--r-lg)] border-2 border-dashed border-brand bg-[color-mix(in_srgb,var(--bg)_82%,transparent)] backdrop-blur-[2px]"
        >
          <span className="flex items-center gap-2 text-[15px] font-semibold text-text">
            <Paperclip className="size-4" aria-hidden="true" />
            Drop files to attach
          </span>
        </div>
      )}
    </div>
  );
}
