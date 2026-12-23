import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";
import { Button } from "@/components/ui/button";
import { DropdownMenu, DropdownMenuCheckboxItem, DropdownMenuContent, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import { ClearFiltersButton } from "./ClearFiltersButton";
import { FilterMenuFooter } from "./FilterMenuFooter";

interface Filters {
  colors: string[];
  sizes: string[];
}

function toggled(values: string[], value: string): string[] {
  return values.includes(value) ? values.filter((candidate) => candidate !== value) : [...values, value];
}

function FilterMenu({ name, options, values, onChange }: { name: string; options: string[]; values: string[]; onChange: (values: string[]) => void }) {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button>{name}</Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent>
        {options.map((option) => (
          <DropdownMenuCheckboxItem key={option} checked={values.includes(option)} onSelect={(event) => event.preventDefault()} onCheckedChange={() => onChange(toggled(values, option))}>
            {option}
          </DropdownMenuCheckboxItem>
        ))}
        <FilterMenuFooter active={values.length > 0} onClear={() => onChange([])} />
      </DropdownMenuContent>
    </DropdownMenu>
  );
}

function FilterBar({ initial }: { initial: Filters }) {
  const [filters, setFilters] = useState(initial);
  return (
    <>
      <FilterMenu name="Colors" options={["red", "blue"]} values={filters.colors} onChange={(colors) => setFilters({ ...filters, colors })} />
      <FilterMenu name="Sizes" options={["small", "large"]} values={filters.sizes} onChange={(sizes) => setFilters({ ...filters, sizes })} />
      <ClearFiltersButton count={filters.colors.length + filters.sizes.length} onClear={() => setFilters({ colors: [], sizes: [] })} />
      <output aria-label="state">{`${filters.colors.join(",")}|${filters.sizes.join(",")}`}</output>
    </>
  );
}

const state = () => screen.getByRole("status", { name: "state" });

describe("FilterMenuFooter", () => {
  it("is_disabled_when_nothing_in_the_category_is_selected", async () => {
    render(<FilterBar initial={{ colors: [], sizes: ["small"] }} />);

    await userEvent.click(screen.getByRole("button", { name: "Colors" }));

    expect(await screen.findByRole("menuitem", { name: "Clear filter" })).toHaveAttribute("aria-disabled", "true");
    expect(screen.getByRole("separator")).toBeInTheDocument();
  });

  it("clears_only_its_category", async () => {
    render(<FilterBar initial={{ colors: ["red", "blue"], sizes: ["small"] }} />);

    await userEvent.click(screen.getByRole("button", { name: "Colors" }));
    await userEvent.click(await screen.findByRole("menuitem", { name: "Clear filter" }));

    await waitFor(() => expect(state()).toHaveTextContent("|small"));
  });
});

describe("ClearFiltersButton", () => {
  it("is_disabled_without_active_filters_and_ignores_clicks", async () => {
    const onClear = vi.fn();
    render(<ClearFiltersButton count={0} onClear={onClear} />);
    const button = screen.getByRole("button", { name: "Clear filters" });

    await userEvent.click(button);

    expect(button).toHaveAttribute("aria-disabled", "true");
    expect(onClear).not.toHaveBeenCalled();
  });

  it("explains_why_it_is_disabled_on_keyboard_focus", async () => {
    render(<ClearFiltersButton count={0} onClear={() => {}} />);

    await userEvent.tab();

    expect(await screen.findByRole("tooltip")).toHaveTextContent("No filters set");
  });

  it("clears_every_category", async () => {
    render(<FilterBar initial={{ colors: ["red"], sizes: ["small", "large"] }} />);
    const button = screen.getByRole("button", { name: "Clear filters" });
    expect(button).not.toHaveAttribute("aria-disabled");

    await userEvent.click(button);

    expect(state()).toHaveTextContent(/^\|$/);
    expect(button).toHaveAttribute("aria-disabled", "true");
  });
});
