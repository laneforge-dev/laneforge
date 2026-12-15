# Agent media: copy images, reference files, stream only images

Status: accepted (#67)

## Context

Agents return images (tool results, generated images) and produce files (written outside the worktree, mentioned in text, or shared). The timeline must show them for managed and observed sessions. Images often live in temporary folders or exist only as base64 in a transcript. Files can be large and change after the agent wrote them. The host is a token-protected local HTTP server; it must not become a general file reader.

## Decision

- Every image and file of a session is a **Media** row in `session_media`, with a set of sources: `Tool`, `Generated`, `Written`, `Mentioned`, `Sent`.
- Images are copied into the blob store when the event is parsed (any size, deduplicated by SHA-256), so they survive temporary-folder clean-up and show what the agent saw.
- Files are references (`id → absolute path`), one row per session and path, never copied. A file that disappears shows as missing.
- Parsers in `Agents/Common/Media` attach `AgentMediaCapture`s to agent events; `SessionMediaRegistry` in `App/Media` registers them in the caller's unit of work and returns `MediaReference`s per event (since #89). Captures are never persisted.
- The host streams image content only. Other files are opened or revealed by the host through the operating system, by media id; the URL never carries a path.
- Mentioned paths count only when a regular file exists at parse time.
- The media list is paged, searched and filtered on the server.

## Consequences

- No in-app preview for non-image files; they open in the system default application.
- Snapshots of images cost disk space; the sweep reclaims it once sessions are deleted.
