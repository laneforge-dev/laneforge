import type { AgentMedia, AgentMediaReference } from "../../../api/types/media";

export function mediaReference(overrides: Partial<AgentMediaReference> = {}): AgentMediaReference {
  return {
    id: "m1",
    kind: "Image",
    sources: ["Tool"],
    name: "shot.png",
    mediaType: "image/png",
    sizeBytes: 2048,
    path: null,
    caption: null,
    line: null,
    ...overrides
  };
}

export function agentMedia(overrides: Partial<AgentMedia> = {}): AgentMedia {
  return {
    id: "m1",
    sessionId: "agent-1",
    kind: "Image",
    sources: ["Generated"],
    name: "shot.png",
    mediaType: "image/png",
    sizeBytes: 2048,
    path: null,
    caption: null,
    eventSequence: 1,
    createdAt: "2026-11-23T10:00:00Z",
    missing: false,
    ...overrides
  };
}
