import { useRef } from "react";
import { Paperclip } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { t } from "@/i18n";
import { Hint } from "../Hint";

interface AttachButtonProps {
  onFiles: (files: File[]) => void;
}

export function AttachButton({ onFiles }: AttachButtonProps) {
  const picker = useRef<HTMLInputElement>(null);

  return (
    <>
      <Hint label={t("attachments.attachTooltip")}>
        <Button type="button" variant="ghost" size="icon-sm" aria-label={t("attachments.attach")} onClick={() => picker.current?.click()}>
          <Paperclip aria-hidden="true" />
        </Button>
      </Hint>
      <Input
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
