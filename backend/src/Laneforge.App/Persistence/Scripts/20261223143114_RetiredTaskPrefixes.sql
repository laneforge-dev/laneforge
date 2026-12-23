CREATE TABLE "retired_task_prefixes" (
    "prefix" TEXT NOT NULL CONSTRAINT "PK_retired_task_prefixes" PRIMARY KEY,
    "next_number" INTEGER NOT NULL
);

INSERT INTO "retired_task_prefixes" ("prefix", "next_number")
SELECT "prefix", max("number") + 1
FROM "tasks"
WHERE "prefix" IS NOT NULL AND "prefix" NOT IN (SELECT "prefix" FROM "repository_task_prefixes")
GROUP BY "prefix";
