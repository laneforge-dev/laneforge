import { useId } from "react";
import { Input } from "@/components/ui/input";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import type { PendingInputQuestion } from "../../api/types/pendingInputs";

export interface QuestionSelection {
  selected: string[];
  other: string;
}

interface PendingQuestionFieldProps {
  question: PendingInputQuestion;
  value: QuestionSelection;
  onChange: (value: QuestionSelection) => void;
}

const otherOption = "other";

export function PendingQuestionField({ question, value, onChange }: PendingQuestionFieldProps) {
  const id = useId();
  const options = question.options.map((option, index) => ({ ...option, value: String(index) }));
  const choices = [...options, { label: "Other", description: null, value: otherOption }];
  const toggle = (option: string) => {
    const selected = value.selected.includes(option)
      ? value.selected.filter((item) => item !== option)
      : [...value.selected, option];
    onChange({ ...value, selected });
  };

  const choicesMarkup = choices.map((option) => (
    <label
      key={option.value}
      className="flex cursor-pointer items-start gap-2.5 rounded-md px-2 py-1.5 hover:bg-secondary"
    >
      {question.multiSelect ? (
        <input
          type="checkbox"
          className="m-0.5 size-4 shrink-0 accent-primary"
          checked={value.selected.includes(option.value)}
          onChange={() => toggle(option.value)}
        />
      ) : (
        <RadioGroupItem value={option.value} className="mt-0.5" />
      )}
      <span className="min-w-0 text-[13px] [overflow-wrap:anywhere]">
        <span>{option.label}</span>
        {option.description && <span className="mt-0.5 block text-xs text-muted-foreground">{option.description}</span>}
      </span>
    </label>
  ));

  return (
    <fieldset className="m-0 grid min-w-0 gap-1.5 border-0 p-0">
      <legend id={id} className="mb-2 text-[13px] font-medium">
        {question.question}
      </legend>
      {question.multiSelect ? choicesMarkup : (
        <RadioGroup
          aria-labelledby={id}
          value={value.selected[0] ?? ""}
          onValueChange={(option) => onChange({ ...value, selected: [option] })}
          className="gap-0"
        >
          {choicesMarkup}
        </RadioGroup>
      )}
      {value.selected.includes(otherOption) && (
        <Input
          aria-label={`Other answer for ${question.question}`}
          value={value.other}
          onChange={(event) => onChange({ ...value, other: event.target.value })}
          placeholder="Type your answer"
        />
      )}
    </fieldset>
  );
}

export function selectedAnswer(question: PendingInputQuestion, value: QuestionSelection): string {
  const labels = question.options.flatMap((option, index) =>
    value.selected.includes(String(index)) ? [option.label] : []
  );
  if (value.selected.includes(otherOption)) {
    if (!value.other.trim()) {
      return "";
    }
    labels.push(value.other.trim());
  }
  return labels.join(", ");
}
