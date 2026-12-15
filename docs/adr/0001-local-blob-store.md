# Local blob store behind IBlobStore

Status: accepted (#67)

## Context

Agent images and user attachments are binary content. Keeping the bytes in SQLite bloats the database, slows vacuum and backups, and prevents streaming. Running an object store service (Azurite, MinIO) would add a second process, a port and a startup dependency to a local-only desktop app.

## Decision

- Binary content goes through `IBlobStore`, an interface shaped like Azure Blob and S3: `PutAsync`, `OpenReadAsync`, `ExistsAsync`, `DeleteAsync`, `ListAsync(prefix)`.
- The first and only implementation is `FileSystemBlobStore` in `App/Blobs` (`IBlobStore` is internal to App), rooted at `ILaneforgeDirectories.Blobs` (`<root>/<sha256[0..2]>/<sha256>`); since #89 this replaces the old `Laneforge.Core/Blobs`.
- Keys are content-addressed by SHA-256, so the same bytes are stored once across sessions and features.
- SQLite stores only metadata rows (`attachments`, `session_media`) that reference a blob key.
- Clean-up is mark-and-sweep: at start and on a timer, blobs no row references and older than about one hour are deleted. No reference counting.
- Attachments move onto the blob store without migrating older attachment folders (alpha).

## Consequences

- Streaming reads stay possible and the database stays small.
- A different backend (Azurite, S3) can be added later without changing callers.
- A crash between writing a blob and its row leaves an orphan blob that the next sweep removes.
