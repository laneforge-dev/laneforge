import { useEffect, useId, useRef } from "react";
import { t } from "@/i18n";
import { Checkbox } from "@/components/ui/checkbox";
import { Input } from "@/components/ui/input";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { lastInputWasPointer } from "@/lib/inputModality";
import type { PendingInputQuestion } from "../../api/types/pendingInputs";

export interface QuestionSelection {
  selected: string[];
  other: string;
}

interface PendingQuestionFieldProps {
  question: PendingInputQuestion;
  value: QuestionSelection;
  onChange: (value: QuestionSelection) => void;
  questionShownAbove?: boolean;
}

const otherOption = "other";

export function PendingQuestionField({ question, value, onChange, questionShownAbove = false }: PendingQuestionFieldProps) {
  const id = useId();
  const options = question.options.map((option, index) => ({ ...option, value: String(index) }));
  const choices = [...options, { label: t("pending.other"), description: null, value: otherOption }];
  const otherChosen = useRef(false);
  const otherInput = useRef<HTMLInputElement>(null);
  const showsOther = value.selected.includes(otherOption);

  useEffect(() => {
    if (!showsOther || !otherChosen.current) {
      return;
    }

    const afterLabelClick = window.setTimeout(() => otherInput.current?.focus());
    return () => window.clearTimeout(afterLabelClick);
  }, [showsOther]);

  const choose = (option: string, selected: string[]) => {
    otherChosen.current = option === otherOption && selected.includes(otherOption) && (question.multiSelect || lastInputWasPointer());
    onChange({ ...value, selected });
  };
  const toggle = (option: string) => {
    const selected = value.selected.includes(option)
      ? value.selected.filter((item) => item !== option)
      : [...value.selected, option];
    choose(option, selected);
  };

  const choicesMarkup = choices.map((option) => (
    <label
      key={option.value}
      className="flex cursor-pointer items-start gap-2.5 rounded-md px-2 py-1.5 hover:bg-secondary"
    >
      {question.multiSelect ? (
        <Checkbox
          className="mt-0.5"
          checked={value.selected.includes(option.value)}
          onCheckedChange={() => toggle(option.value)}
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
      <legend id={id} className={questionShownAbove ? "sr-only" : "mb-2 text-[13px] font-medium"}>
        {question.question}
      </legend>
      {question.multiSelect ? choicesMarkup : (
        <RadioGroup
          aria-labelledby={id}
          value={value.selected[0] ?? ""}
          onValueChange={(option) => choose(option, [option])}
          className="gap-0"
        >
          {choicesMarkup}
        </RadioGroup>
      )}
      {showsOther && (
        <Input
          ref={otherInput}
          aria-label={t("pending.otherAnswerFor", { question: question.question })}
          value={value.other}
          onChange={(event) => onChange({ ...value, other: event.target.value })}
          placeholder={t("pending.typeAnswer")}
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
