export type AgentId = "claude-code" | "codex";

export const scenario = {
  answer: (text: string) => text,
  edit: (file: string, text: string) => `EDIT ${file} ${text}`,
  approval: (command: string) => `ASK ${command}`,
  question: (question: string) => `QUESTION ${question}`,
  longStream: () => "LONG",
  failure: () => "FAIL",
  crash: () => "CRASH",
  verify: () => "VERIFY"
};

export const scenarioReplies = {
  answer: (text: string) => `Done thinking about: ${text}`,
  codexAnswer: (text: string) => `Looked into: ${text}`,
  edit: (file: string, text: string) => `Edited ${file} and committed: ${text}`,
  approved: (command: string) => `Approved and ran: ${command}`,
  picked: (label: string) => `You picked: ${label}`,
  longStep: /Still working, step \d+/,
  longStopped: "Stopped the long run.",
  failure: "Something went wrong.",
  verify: "All 3 test runs passed."
};

export const questionOptions = ["Option A", "Option B"] as const;
