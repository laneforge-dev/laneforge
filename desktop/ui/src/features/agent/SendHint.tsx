import type { ReactElement } from "react";
import { Hint } from "../../components/Hint";
import { keyParts } from "@/lib/keys";
import { ReasonHint } from "../../components/IconAction";

export function SendHint({ label, reason, hint, children }: { label: string; reason: string | null; hint: string | null; children: ReactElement }) {
  if (reason) {
    return (
      <ReasonHint label={label} reason={reason}>
        {children}
      </ReasonHint>
    );
  }

  const content = hint ? (
    <span className="grid max-w-72 gap-0.5">
      <span>{label}</span>
      <span className="tooltip-secondary">{hint}</span>
    </span>
  ) : (
    label
  );
  return (
    <Hint label={content} keys={keyParts({ key: "↵", mod: true })}>
      {children}
    </Hint>
  );
}
