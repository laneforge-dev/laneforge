import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";
import { HeaderAction } from "../HeaderAction";
import { PageHeader, TabbedPage } from "./TabbedPage";

type Tab = "first" | "second" | "third";

const tabs: { value: Tab; label: string }[] = [
  { value: "first", label: "First" },
  { value: "second", label: "Second" },
  { value: "third", label: "Third" }
];

function FirstView() {
  return (
    <>
      <PageHeader subtitle="First subtitle" />
      <p>First body</p>
    </>
  );
}

function SecondView({ onEdit }: { onEdit: () => void }) {
  return (
    <>
      <PageHeader subtitle="Second subtitle">
        <HeaderAction label="Edit" icon={<span aria-hidden="true" />} keys={["E"]} onClick={onEdit} />
      </PageHeader>
      <p>Second body</p>
    </>
  );
}

function ThirdView() {
  return <p>Third body</p>;
}

function Host({ onEdit = () => {} }: { onEdit?: () => void }) {
  const [value, setValue] = useState<Tab>("first");
  return (
    <TabbedPage title="Usage" tabsLabel="Usage" tabs={tabs} value={value} onChange={setValue} panelLabel={tabs.find((tab) => tab.value === value)!.label}>
      {value === "first" && <FirstView />}
      {value === "second" && <SecondView onEdit={onEdit} />}
      {value === "third" && <ThirdView />}
    </TabbedPage>
  );
}

function header() {
  return document.querySelector('[data-slot="topbar"]');
}

describe("TabbedPage", () => {
  it("keeps_the_header_and_tabs_mounted_across_sub_page_switches", () => {
    render(<Host />);
    const firstHeader = header();
    const firstTabs = screen.getByRole("tablist", { name: "Usage" });
    const firstHeading = screen.getByRole("heading", { name: "Usage", level: 2 });

    fireEvent.click(screen.getByRole("tab", { name: "Second" }));
    fireEvent.click(screen.getByRole("tab", { name: "Third" }));

    expect(screen.getByText("Third body")).toBeInTheDocument();
    expect(header()).toBe(firstHeader);
    expect(screen.getByRole("tablist", { name: "Usage" })).toBe(firstTabs);
    expect(screen.getByRole("heading", { name: "Usage", level: 2 })).toBe(firstHeading);
    expect(screen.getByRole("tab", { name: "Third" })).toHaveAttribute("aria-selected", "true");
    expect(screen.getByRole("tabpanel", { name: "Third" })).toHaveTextContent("Third body");
  });

  it("shows_the_subtitle_and_header_actions_of_the_current_sub_page_only", async () => {
    const onEdit = vi.fn();
    render(<Host onEdit={onEdit} />);
    const subtitle = document.querySelector('[data-slot="topbar-subtitle"]');
    const actions = document.querySelector('[data-slot="topbar-actions"]');

    await waitFor(() => expect(subtitle).toHaveTextContent("First subtitle"));
    expect(actions).toBeEmptyDOMElement();
    expect(screen.queryByRole("button", { name: "Edit" })).not.toBeInTheDocument();

    fireEvent.click(screen.getByRole("tab", { name: "Second" }));

    expect(subtitle).toHaveTextContent("Second subtitle");
    expect(subtitle).not.toHaveTextContent("First subtitle");
    const edit = screen.getByRole("button", { name: "Edit" });
    expect(header()).toContainElement(edit);
    expect(edit).toHaveAttribute("aria-keyshortcuts", "E");
    fireEvent.click(edit);
    expect(onEdit).toHaveBeenCalledTimes(1);

    fireEvent.click(screen.getByRole("tab", { name: "Third" }));

    expect(subtitle).toBeEmptyDOMElement();
    expect(actions).toBeEmptyDOMElement();
    expect(screen.queryByRole("button", { name: "Edit" })).not.toBeInTheDocument();
  });

  it("renders_nothing_for_a_page_header_outside_a_tabbed_page", () => {
    const { container } = render(
      <PageHeader subtitle="Lonely">
        <button type="button">Action</button>
      </PageHeader>
    );

    expect(container).toBeEmptyDOMElement();
  });
});
