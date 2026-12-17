CREATE TABLE "ef_temp_operation_steps" (
    "id" INTEGER NOT NULL CONSTRAINT "PK_operation_steps" PRIMARY KEY,
    "operation_id" TEXT NOT NULL,
    "ordinal" INTEGER NOT NULL,
    "phase" TEXT NOT NULL,
    "command" TEXT NOT NULL,
    "payload" TEXT NOT NULL,
    "created_at" TEXT NOT NULL,
    CONSTRAINT "FK_operation_steps_operations_operation_id" FOREIGN KEY ("operation_id") REFERENCES "operations" ("id") ON DELETE CASCADE
);

INSERT INTO "ef_temp_operation_steps" ("id", "operation_id", "ordinal", "phase", "command", "payload", "created_at")
SELECT "id", "operation_id", "ordinal", "phase", "command", "payload", "created_at"
FROM "operation_steps";

CREATE TABLE "ef_temp_agent_events" (
    "id" INTEGER NOT NULL CONSTRAINT "PK_agent_events" PRIMARY KEY,
    "session_id" TEXT NOT NULL,
    "sequence" INTEGER NOT NULL,
    "kind" TEXT NOT NULL,
    "payload" TEXT NOT NULL,
    "created_at" TEXT NOT NULL,
    CONSTRAINT "FK_agent_events_agent_sessions_session_id" FOREIGN KEY ("session_id") REFERENCES "agent_sessions" ("id") ON DELETE CASCADE
);

INSERT INTO "ef_temp_agent_events" ("id", "session_id", "sequence", "kind", "payload", "created_at")
SELECT "id", "session_id", "sequence", "kind", "payload", "created_at"
FROM "agent_events";

PRAGMA foreign_keys = 0;

DROP TABLE "operation_steps";

ALTER TABLE "ef_temp_operation_steps" RENAME TO "operation_steps";

DROP TABLE "agent_events";

ALTER TABLE "ef_temp_agent_events" RENAME TO "agent_events";

PRAGMA foreign_keys = 1;

CREATE UNIQUE INDEX "ux_operation_steps_operation_id_phase_ordinal" ON "operation_steps" ("operation_id", "phase", "ordinal");

CREATE INDEX "ix_agent_events_kind_created_at" ON "agent_events" ("kind", "created_at");

CREATE UNIQUE INDEX "ux_agent_events_session_id_sequence" ON "agent_events" ("session_id", "sequence");
