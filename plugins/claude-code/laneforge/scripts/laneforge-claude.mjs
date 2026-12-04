import { spawn, execFile } from "node:child_process";
import { randomUUID } from "node:crypto";
import { mkdtemp, readFile, rm } from "node:fs/promises";
import { homedir, tmpdir } from "node:os";
import { join } from "node:path";
import { createInterface } from "node:readline/promises";
import { setTimeout as delay } from "node:timers/promises";
import { fileURLToPath } from "node:url";
import { promisify } from "node:util";

const run = promisify(execFile);
const plugin = fileURLToPath(new URL("..", import.meta.url));
const discoveryPath = process.env.LANEFORGE_HOOK_FILE ?? join(homedir(), ".laneforge", "hook.json");
const launchId = randomUUID();
const uuid = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;
let child;
let terminating = false;

process.on("SIGINT", () => {
  if (!child) {
    process.exit(130);
  }
});
process.on("SIGTERM", () => {
  terminating = true;
  if (child) {
    child.kill("SIGTERM");
  } else {
    process.exit(143);
  }
});

async function activeAgents() {
  try {
    const { stdout } = await run("claude", ["agents", "--json"], { timeout: 4000 });
    const agents = JSON.parse(stdout);
    return Array.isArray(agents) ? agents : null;
  } catch {
    return null;
  }
}

async function host(phase, session, pid) {
  try {
    const { port, token } = JSON.parse(await readFile(discoveryPath, "utf8"));
    if (!Number.isInteger(port) || port < 1 || port > 65535 || !/^[0-9a-f]{64}$/.test(token)) {
      return null;
    }
    const response = await fetch(`http://127.0.0.1:${port}/api/hooks/claude-code/launcher`, {
      method: "POST",
      headers: { authorization: `Bearer ${token}`, "content-type": "application/json" },
      body: JSON.stringify({ phase, sessionId: session.session_id, launchId, pid }),
      signal: AbortSignal.timeout(6000),
    });
    return response.ok ? await response.text() : null;
  } catch {
    return null;
  }
}

async function sessionFor(file) {
  try {
    const session = JSON.parse(await readFile(file, "utf8"));
    return uuid.test(session.session_id) && typeof session.cwd === "string" ? session : null;
  } catch {
    return null;
  }
}

async function runInteractive(args, cwd, file) {
  await rm(file, { force: true });
  const processChild = spawn("claude", ["--plugin-dir", plugin, ...args], {
    cwd,
    env: { ...process.env, LANEFORGE_CLAUDE_SESSION_FILE: file },
    stdio: "inherit",
  });
  child = processChild;
  const exited = new Promise(resolve => {
    processChild.once("exit", (code, signal) => resolve({ code, signal }));
    processChild.once("error", error => {
      console.error(error.message);
      resolve({ code: 1 });
    });
  });
  const polling = new AbortController();
  let handoff = null;
  const monitor = async () => {
    while (!polling.signal.aborted && !terminating) {
      const session = await sessionFor(file);
      if (session && await host("running", session, processChild.pid) === "stop") {
        const active = await activeAgents();
        if (!polling.signal.aborted && !terminating && active?.some(agent =>
          agent.sessionId === session.session_id && agent.pid === processChild.pid && agent.status === "idle")) {
          if (processChild.kill("SIGTERM")) {
            handoff = session;
          }
          return;
        }
      }
      await delay(1000, undefined, { signal: polling.signal }).catch(() => {});
    }
  };
  const monitoring = monitor();
  const result = await exited;
  polling.abort();
  child = undefined;
  await monitoring;
  if (!handoff || terminating) {
    return { code: result.code ?? (result.signal === "SIGINT" ? 130 : 143) };
  }

  let transfer;
  for (let attempt = 0; attempt < 3; attempt++) {
    transfer = await host("exited", handoff, processChild.pid);
    if (transfer === "moved") {
      break;
    }
    await delay(1000);
  }
  if (transfer !== "moved") {
    console.error(`Laneforge could not confirm the handoff for Claude session ${handoff.session_id}.`);
    return { code: 1 };
  }

  console.log("Claude session moved to Laneforge. Press Enter to bring it back here.");
  const input = createInterface({ input: process.stdin, output: process.stdout });
  const closed = new AbortController();
  input.once("close", () => closed.abort());
  try {
    await input.question("", { signal: closed.signal });
  } catch {
    return { code: 0 };
  } finally {
    input.close();
  }

  let status = await host("return", handoff, processChild.pid);
  if (status === "busy") {
    console.log("Waiting for Claude to finish its turn in Laneforge…");
    while (status === "busy") {
      await delay(1000);
      status = await host("return", handoff, processChild.pid);
    }
  }

  const active = status === "returned" ? await activeAgents() : null;
  if (!active || active.some(agent => agent.sessionId === handoff.session_id)) {
    console.error(`Laneforge could not verify that Claude session ${handoff.session_id} was released.`);
    return { code: 1 };
  }

  return { resume: handoff };
}

const directory = await mkdtemp(join(tmpdir(), "laneforge-claude-"));
const sessionFile = join(directory, "session.json");
try {
  let argumentsForClaude = process.argv.slice(2);
  let cwd = process.cwd();
  for (;;) {
    const result = await runInteractive(argumentsForClaude, cwd, sessionFile);
    if (!result.resume) {
      process.exitCode = result.code;
      break;
    }

    argumentsForClaude = ["--resume", result.resume.session_id];
    cwd = result.resume.cwd;
  }
} finally {
  await rm(directory, { recursive: true, force: true });
}
