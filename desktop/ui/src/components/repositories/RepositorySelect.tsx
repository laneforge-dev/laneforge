import { FolderGit2 } from "lucide-react";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { t } from "@/i18n";
import type { Repository } from "../../api/types/repositories";
import { propertyChipClass } from "../Chip";

export const compactSelectTrigger = `${propertyChipClass} w-auto pr-2 pl-2 [&>span]:flex [&>span]:items-center [&>span]:gap-1.5 [&>svg:last-child]:size-3`;

interface RepositorySelectProps {
  repositories: readonly Repository[];
  value: string;
  onChange: (repositoryId: string) => void;
  disabled?: boolean;
  invalid?: boolean;
  describedBy?: string;
  testId?: string;
  onCloseAutoFocus?: (event: Event) => void;
}

export function RepositorySelect({ repositories, value, onChange, disabled, invalid, describedBy, testId, onCloseAutoFocus }: RepositorySelectProps) {
  return (
    <Select value={value} onValueChange={onChange} disabled={disabled}>
      <SelectTrigger aria-label={t("tasks.field.repository")} aria-invalid={invalid || undefined} aria-describedby={describedBy} data-testid={testId} className={compactSelectTrigger}>
        <FolderGit2 className="size-3.5 text-muted-foreground" aria-hidden="true" />
        <SelectValue placeholder={t("tasks.new.chooseRepository")} />
      </SelectTrigger>
      <SelectContent onCloseAutoFocus={onCloseAutoFocus}>
        {repositories.map((candidate) => (
          <SelectItem key={candidate.id} value={candidate.id}>
            {candidate.name}
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}
