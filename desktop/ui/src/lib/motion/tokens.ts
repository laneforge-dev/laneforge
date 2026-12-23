export const motionDuration = { fast: 120, base: 180, slow: 260 } as const;
export const motionEase = "cubic-bezier(0.32, 0.72, 0, 1)";
export const motionEaseExit = "cubic-bezier(0.32, 0, 0.67, 0)";
export const motionShift = 4;
export const motionSlide = 8;
export const motionStagger = motionDuration.fast / 3;
export const maxStaggeredItems = 6;

export type MotionDuration = keyof typeof motionDuration;
