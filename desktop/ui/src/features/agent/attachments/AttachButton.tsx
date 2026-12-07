import { useRef } from "react";
import { Plus } from "lucide-react";
import { Button } from "@/components/ui/button";

interface AttachButtonProps {
  onFiles: (files: File[]) => void;
}

export function AttachButton({ onFiles }: AttachButtonProps) {
  const picker = useRef<HTMLInputElement>(null);

  return (
    <>
      <Button type="button" variant="ghost" size="icon-sm" aria-label="Attach files" title="Attach files" onClick={() => picker.current?.click()}>
        <Plus aria-hidden="true" />
      </Button>
      <input
        ref={picker}
        type="file"
        multiple
        hidden
        data-testid="attachment-picker"
        onChange={(event) => {
          const files = Array.from(event.target.files ?? []);
          event.target.value = "";
          if (files.length > 0) {
            onFiles(files);
          }
        }}
      />
    </>
  );
}
