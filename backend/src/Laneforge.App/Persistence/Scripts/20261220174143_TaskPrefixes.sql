DROP INDEX "ux_tasks_repository_id_number";

DROP INDEX "ux_repositories_task_prefix";

ALTER TABLE "tasks" ADD "prefix" TEXT NULL;

CREATE TABLE "repository_task_prefixes" (
    "id" TEXT NOT NULL CONSTRAINT "PK_repository_task_prefixes" PRIMARY KEY,
    "repository_id" TEXT NOT NULL,
    "prefix" TEXT NOT NULL,
    "position" INTEGER NOT NULL,
    "is_default" INTEGER NOT NULL,
    "next_number" INTEGER NOT NULL,
    CONSTRAINT "FK_repository_task_prefixes_repositories_repository_id" FOREIGN KEY ("repository_id") REFERENCES "repositories" ("id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX "ux_tasks_repository_id_prefix_number" ON "tasks" ("repository_id", "prefix", "number");

CREATE UNIQUE INDEX "ux_repository_task_prefixes_is_default_repository_id" ON "repository_task_prefixes" ("is_default", "repository_id") WHERE is_default = 1;

CREATE UNIQUE INDEX "ux_repository_task_prefixes_prefix" ON "repository_task_prefixes" ("prefix");

CREATE UNIQUE INDEX "ux_repository_task_prefixes_repository_id_position" ON "repository_task_prefixes" ("repository_id", "position");

INSERT INTO "repository_task_prefixes" ("id", "repository_id", "prefix", "position", "is_default", "next_number")
SELECT "id", "id", "task_prefix", 0, 1, "next_task_number"
FROM "repositories"
WHERE "task_prefix" IS NOT NULL AND "task_prefix" <> '' AND "deleted_at" IS NULL;

UPDATE "tasks"
SET "prefix" = (SELECT NULLIF("repositories"."task_prefix", '') FROM "repositories" WHERE "repositories"."id" = "tasks"."repository_id");

CREATE TABLE "ef_temp_repositories" (
    "id" TEXT NOT NULL CONSTRAINT "PK_repositories" PRIMARY KEY,
    "base_branch" TEXT NOT NULL,
    "deleted_at" TEXT NULL,
    "name" TEXT NOT NULL,
    "path" TEXT NOT NULL,
    "registered_at" TEXT NOT NULL
);

INSERT INTO "ef_temp_repositories" ("id", "base_branch", "deleted_at", "name", "path", "registered_at")
SELECT "id", "base_branch", "deleted_at", "name", "path", "registered_at"
FROM "repositories";

PRAGMA foreign_keys = 0;

DROP TABLE "repositories";

ALTER TABLE "ef_temp_repositories" RENAME TO "repositories";

PRAGMA foreign_keys = 1;

CREATE UNIQUE INDEX "ux_repositories_path" ON "repositories" ("path") WHERE deleted_at IS NULL;
