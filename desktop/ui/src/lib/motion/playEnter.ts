import { useLayoutEffect, useRef, type RefObject } from "react";
import { prefersReducedMotion } from "./reducedMotion";
import { motionDuration, motionEase, motionShift, type MotionDuration } from "./tokens";

export type EnterMotion = "fade" | "rise" | "tick";

const enterAnimationId = "lf-enter";

export const enterKeyframes: Record<EnterMotion, Keyframe[]> = {
  fade: [{ opacity: 0 }, { opacity: 1 }],
  rise: [
    { opacity: 0, transform: `translateY(${motionShift}px)` },
    { opacity: 1, transform: "none" }
  ],
  tick: [
    { opacity: 0.2, transform: "translateY(-2px)" },
    { opacity: 1, transform: "none" }
  ]
};

export function playEnter(element: Element | null, motion: EnterMotion, duration: MotionDuration = "base"): Animation | null {
  if (!element || typeof element.animate !== "function" || prefersReducedMotion()) {
    return null;
  }
  for (const running of element.getAnimations?.() ?? []) {
    if (running.id === enterAnimationId) {
      running.cancel();
    }
  }
  const animation = element.animate(enterKeyframes[motion], { duration: motionDuration[duration], easing: motionEase });
  animation.id = enterAnimationId;
  return animation;
}

function always(): boolean {
  return true;
}

export function useEnterOnChange(
  target: RefObject<Element | null>,
  value: unknown,
  motion: EnterMotion,
  duration: MotionDuration = "base",
  shouldPlay: () => boolean = always
): void {
  const previous = useRef(value);

  useLayoutEffect(() => {
    if (Object.is(previous.current, value)) {
      return;
    }
    previous.current = value;
    if (shouldPlay()) {
      playEnter(target.current, motion, duration);
    }
  }, [target, value, motion, duration, shouldPlay]);
}
