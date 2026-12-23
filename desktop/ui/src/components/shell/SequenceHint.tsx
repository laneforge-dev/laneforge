import { Kbd } from "@/components/ui/kbd";
import { t } from "@/i18n";
import { appCommands, sequenceLeader, type AppCommandId } from "../../app/appCommands";

const targets: AppCommandId[] = ["home", "tasks", "repositories", "limits", "settings"];

export function SequenceHint() {
  return (
    <div
      role="status"
      className="pointer-events-none fixed bottom-4 left-1/2 z-50 flex -translate-x-1/2 items-center gap-2 rounded-lg bg-surface px-3 py-2 text-[12px] shadow-overlay"
    >
      <Kbd>{sequenceLeader.toUpperCase()}</Kbd>
      <span className="text-muted-foreground">{t("shortcuts.then")}</span>
      {targets.map((id) => (
        <span key={id} className="flex items-center gap-1">
          <Kbd>{appCommands[id].sequence?.toUpperCase()}</Kbd>
          {t(appCommands[id].labelKey)}
        </span>
      ))}
    </div>
  );
}
