import { readFileSync } from "node:fs";
import path from "node:path";
import { render } from "@testing-library/react";
import { useRef } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { AnimatedValue, CrossFade } from "@/components/motion";
import { motionDuration, motionEase, useEnterOnChange } from ".";

const motionCss = readFileSync(path.resolve(import.meta.dirname, "../../styles/motion.css"), "utf8");
const animate = vi.fn();

function reducedMotion(matches: boolean) {
  vi.stubGlobal("matchMedia", (query: string) => ({
    matches: matches && query.includes("prefers-reduced-motion"),
    media: query,
    addEventListener() {},
    removeEventListener() {}
  }));
}

function Probe({ value }: { value: string }) {
  const element = useRef<HTMLDivElement>(null);
  useEnterOnChange(element, value, "rise");
  return <div ref={element}>{value}</div>;
}

beforeEach(() => {
  animate.mockReset();
  animate.mockReturnValue({ id: "" });
  Object.defineProperty(Element.prototype, "animate", { configurable: true, value: animate });
  reducedMotion(false);
});

afterEach(() => {
  Reflect.deleteProperty(Element.prototype, "animate");
  vi.unstubAllGlobals();
});

describe("useEnterOnChange", () => {
  it("does not animate on the first render", () => {
    render(<Probe value="chat" />);

    expect(animate).not.toHaveBeenCalled();
  });

  it("does not animate when a re-render keeps the value", () => {
    const view = render(<Probe value="chat" />);
    view.rerender(<Probe value="chat" />);

    expect(animate).not.toHaveBeenCalled();
  });

  it("plays one enter animation when the value changes", () => {
    const view = render(<Probe value="chat" />);
    view.rerender(<Probe value="diff" />);

    expect(animate).toHaveBeenCalledTimes(1);
    const [keyframes, options] = animate.mock.calls[0];
    expect(keyframes[0]).toEqual({ opacity: 0, transform: "translateY(4px)" });
    expect(options).toEqual({ duration: motionDuration.base, easing: motionEase });
  });

  it("stays still when the user prefers reduced motion", () => {
    reducedMotion(true);
    const view = render(<Probe value="chat" />);
    view.rerender(<Probe value="diff" />);

    expect(animate).not.toHaveBeenCalled();
  });
});

describe("CrossFade and AnimatedValue", () => {
  it("cross-fades content only when its value changes", () => {
    const view = render(<CrossFade value="general">General</CrossFade>);
    view.rerender(<CrossFade value="general">General again</CrossFade>);
    expect(animate).not.toHaveBeenCalled();

    view.rerender(<CrossFade value="agents">Agents</CrossFade>);
    expect(animate).toHaveBeenCalledTimes(1);
  });

  it("ticks a number with the fast duration", () => {
    const view = render(<AnimatedValue value={2}>2</AnimatedValue>);
    view.rerender(<AnimatedValue value={3}>3</AnimatedValue>);

    expect(animate).toHaveBeenCalledTimes(1);
    expect(animate.mock.calls[0][1]).toEqual({ duration: motionDuration.fast, easing: motionEase });
  });
});

describe("motion tokens", () => {
  it("match the CSS variables", () => {
    expect(motionCss).toContain(`--motion-fast: ${motionDuration.fast}ms;`);
    expect(motionCss).toContain(`--motion-base: ${motionDuration.base}ms;`);
    expect(motionCss).toContain(`--motion-slow: ${motionDuration.slow}ms;`);
    expect(motionCss).toContain(`--motion-ease: ${motionEase};`);
  });

  it("stay within the quiet motion budget", () => {
    expect(Math.max(...Object.values(motionDuration))).toBeLessThanOrEqual(280);
  });
});
