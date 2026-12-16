ALTER TABLE "resolved_pending_inputs" RENAME COLUMN "title" TO "action";

ALTER TABLE "resolved_pending_inputs" ADD "working_directory" TEXT NULL;

UPDATE "resolved_pending_inputs"
SET "detail" = CASE WHEN "kind" = 'question' THEN COALESCE("detail", "action") ELSE "detail" END,
    "action" = CASE
        WHEN "kind" = 'question' THEN 'answer-questions'
        WHEN "kind" = 'plan' THEN 'review-plan'
        WHEN "kind" = 'elicitation' THEN 'provide-server-input'
        WHEN "tool_name" = 'Bash' THEN 'run-command'
        WHEN "tool_name" IN ('Edit', 'MultiEdit', 'NotebookEdit') THEN 'edit-file'
        WHEN "tool_name" = 'Write' THEN 'write-file'
        WHEN "tool_name" = 'FileChange' THEN 'apply-file-changes'
        WHEN "tool_name" = 'WebFetch' THEN 'fetch-page'
        WHEN "tool_name" = 'WebSearch' THEN 'search-web'
        ELSE 'use-tool'
    END;
