CREATE INDEX "ix_agent_sessions_updated_at" ON "agent_sessions" ("updated_at", "id") WHERE deleted_at IS NULL;
