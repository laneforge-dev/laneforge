# Attachments, media and blobs

## Purpose

- An **attachment** is a file the user gives to an agent or a task.
- **Media** is an image or file that comes from an agent.
- A **blob** is the stored content of either, addressed by its SHA-256 hash.

## Blobs

- Content goes through `IBlobStore`. `FileSystemBlobStore` keeps it in the `blobs` folder. SQLite holds only metadata, which keeps the database small and lets content be streamed.
- The same content is stored once. There is no reference count: a sweep deletes blobs that no row references and that are older than one hour. The delay protects a blob whose row is not committed yet.
- Write the blob before the commit. A crash in between leaves an orphan for the sweep.

## Attachments

- Add and link them only through `AttachmentStore` and `IAttachmentLinks`. The sweep and the task purge remove rows directly.
- An attachment belongs to sessions and tasks through join tables. One that is linked nowhere is staged and is deleted after 24 hours.
- Laneforge never writes an attachment into the worktree, because it would show up as a change of the lane.
- Limits are in `AttachmentLimits`.

## Media

- Change media only through `SessionMediaRegistry`. There is one row per session and path or image, with every source it came from: tool, generated, written, mentioned, sent.
- **Images are copied** into the blob store when the event is applied. They often live in temporary folders or only inside a transcript.
- **Files are referenced** by path, never copied. A file that disappears shows as missing.
- A path mentioned in text counts only if the file exists at that moment.

## Serving content

- The host streams the content of media and attachments. Files are opened or revealed by the operating system through `IFileLauncher`.
- A URL carries the media id, never a path. Otherwise the host would be a general file reader for anyone with the token.
- Responses have `nosniff`. Media and task attachments also have a sandboxed content security policy; give it to every new content route.
