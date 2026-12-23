import { readFileSync } from "node:fs";

const allowedFirstWords = new Set([
  "rtk",
  "cd", "echo", "printf", "test", "[", "[[", "]]", "read", "export", "source", ".", "eval",
  "set", "unset", "true", "false", "exit", "return", "local", "declare", "shift", "trap",
  "wait", "pwd", "type", "command", "alias", "let", "break", "continue", ":",
  "if", "then", "else", "elif", "fi", "for", "while", "until", "do", "done",
  "case", "esac", "function", "in", "select", "time", "!", "{", "}",
]);

const prefixWords = new Set(["!", "{", "then", "do", "else", "elif", "if", "while", "until", "time"]);

function stripHeredocBodies(command) {
  const lines = command.split("\n");
  const kept = [];
  let terminator = null;
  for (const line of lines) {
    if (terminator !== null) {
      if (line.trim() === terminator) terminator = null;
      continue;
    }
    kept.push(line);
    const match = line.match(/<<-?\s*(['"]?)([A-Za-z_][A-Za-z0-9_]*)\1/);
    if (match) terminator = match[2];
  }
  return kept.join("\n");
}

function findClosingParen(command, start) {
  let depth = 1;
  let quote = null;
  for (let i = start; i < command.length; i++) {
    const ch = command[i];
    if (ch === "\\" && quote !== "'") {
      i++;
      continue;
    }
    if (quote) {
      if (ch === quote) quote = null;
      continue;
    }
    if (ch === "'" || ch === '"') {
      quote = ch;
      continue;
    }
    if (ch === "(") depth++;
    if (ch === ")" && --depth === 0) return i;
  }
  return command.length;
}

function splitSegments(command) {
  const segments = [];
  let current = "";
  let quote = null;
  for (let i = 0; i < command.length; i++) {
    const ch = command[i];
    if (quote === '"' && ch === "$" && command[i + 1] === "(") {
      const end = findClosingParen(command, i + 2);
      segments.push(...splitSegments(command.slice(i + 2, end)));
      current += command.slice(i, end + 1);
      i = end;
      continue;
    }
    if (quote === '"' && ch === "`") {
      let end = command.indexOf("`", i + 1);
      if (end === -1) end = command.length;
      segments.push(...splitSegments(command.slice(i + 1, end)));
      current += command.slice(i, end + 1);
      i = end;
      continue;
    }
    if (quote) {
      current += ch;
      if (ch === "\\" && quote === '"' && i + 1 < command.length) {
        current += command[++i];
      } else if (ch === quote) {
        quote = null;
      }
      continue;
    }
    if (ch === "\\" && i + 1 < command.length) {
      current += ch + command[++i];
      continue;
    }
    if (ch === "'" || ch === '"') {
      quote = ch;
      current += ch;
      continue;
    }
    if (ch === "$" && command[i + 1] === "(") {
      segments.push(current);
      current = "";
      i++;
      continue;
    }
    if (ch === ">" || ch === "<") {
      current += ch;
      if (command[i + 1] === "&") current += command[++i];
      continue;
    }
    if (";|&()\n`".includes(ch)) {
      segments.push(current);
      current = "";
      continue;
    }
    current += ch;
  }
  segments.push(current);
  return segments;
}

function firstWord(segment) {
  const words = segment.trim().split(/\s+/).filter(Boolean);
  for (const word of words) {
    if (/^[A-Za-z_][A-Za-z0-9_]*=/.test(word)) continue;
    if (prefixWords.has(word)) continue;
    return word;
  }
  return null;
}

let input;
try {
  input = JSON.parse(readFileSync(0, "utf8"));
} catch {
  process.exit(0);
}

const command = input?.tool_input?.command;
if (typeof command !== "string" || command.trim() === "") process.exit(0);

const offenders = [];
for (const segment of splitSegments(stripHeredocBodies(command))) {
  const word = firstWord(segment);
  if (word === null || allowedFirstWords.has(word)) continue;
  offenders.push(word);
}

if (offenders.length > 0) {
  const unique = [...new Set(offenders)];
  process.stderr.write(
    `Blocked: external programs must be prefixed with rtk (house rule in AGENTS.md). ` +
    `This also applies to programs and scripts called by path. ` +
    `Missing prefix on: ${unique.join(", ")}. ` +
    `Rewrite as e.g. "rtk ${unique[0]} ...". Shell builtins (cd, echo, printf, test) stay unprefixed.\n`
  );
  process.exit(2);
}

process.exit(0);
