import { Check } from "lucide-react";
import { RadioGroup as RadioGroupPrimitive } from "radix-ui";
import { cn } from "@/lib/utils";
import { accentForeground } from "../domain/appearance/accentColor";

interface Swatch {
  value: string;
  label: string;
}

interface SwatchGroupProps {
  label: string;
  swatches: readonly Swatch[];
  value: string | null;
  onChange: (value: string) => void;
  shape?: "square" | "round";
  className?: string;
}

export function SwatchGroup({ label, swatches, value, onChange, shape = "square", className }: SwatchGroupProps) {
  const corner = shape === "round" ? "rounded-full" : "rounded-sm";
  return (
    <RadioGroupPrimitive.Root aria-label={label} value={value ?? ""} onValueChange={onChange} loop className={cn("flex flex-wrap gap-1.5", className)}>
      {swatches.map((swatch) => (
        <RadioGroupPrimitive.Item
          key={swatch.value}
          value={swatch.value}
          aria-label={swatch.label}
          data-swatch={swatch.value}
          className={cn("grid size-6 cursor-pointer place-items-center outline-none transition-transform duration-fast hover:scale-110 focus-ring", corner)}
        >
          <span aria-hidden="true" className={cn("grid size-4 place-items-center border border-line", shape === "round" ? "rounded-full" : "rounded-[3px]")} style={{ background: swatch.value, color: accentForeground(swatch.value) }}>
            <RadioGroupPrimitive.Indicator forceMount className="grid place-items-center data-[state=unchecked]:hidden">
              <Check className="size-3" strokeWidth={3} />
            </RadioGroupPrimitive.Indicator>
          </span>
        </RadioGroupPrimitive.Item>
      ))}
    </RadioGroupPrimitive.Root>
  );
}
