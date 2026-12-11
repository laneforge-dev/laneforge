const icons = {
  home: '<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="3" y="3" width="7" height="7" rx="1"/><rect x="14" y="3" width="7" height="7" rx="1"/><rect x="3" y="14" width="7" height="7" rx="1"/><rect x="14" y="14" width="7" height="7" rx="1"/></svg>',
  agents: '<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="4" y="7" width="16" height="12" rx="3"/><path d="M9 12h.01M15 12h.01M9 16h6M12 7V4M9 4h6"/></svg>',
  inbox: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 13h4l2 3h4l2-3h4"/><path d="M5.5 6h13L21 13v5a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-5z"/></svg>',
  radar: '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="9"/><circle cx="12" cy="12" r="5"/><path d="M12 12 18.5 7.5M12 3v2M3 12h2M12 19v2M19 12h2"/></svg>',
  costs: '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="9"/><path d="M16 8.5c-.8-.9-2-1.5-3.5-1.5-2 0-3.5 1-3.5 2.5 0 3.5 7 1.5 7 5 0 1.5-1.5 2.5-3.5 2.5-1.6 0-3-.6-4-1.7M12 5v14"/></svg>',
  optimization: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="m13 2-1 7h7l-8 13 1-8H5z"/></svg>',
  settings: '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.7 1.7 0 0 0 .3 1.9l.1.1-2.8 2.8-.1-.1a1.7 1.7 0 0 0-1.9-.3 1.7 1.7 0 0 0-1 1.6v.2h-4V21a1.7 1.7 0 0 0-1-1.6 1.7 1.7 0 0 0-1.9.3l-.1.1L4.2 17l.1-.1a1.7 1.7 0 0 0 .3-1.9A1.7 1.7 0 0 0 3 14H2.8v-4H3a1.7 1.7 0 0 0 1.6-1 1.7 1.7 0 0 0-.3-1.9L4.2 7 7 4.2l.1.1A1.7 1.7 0 0 0 9 4.6 1.7 1.7 0 0 0 10 3V2.8h4V3a1.7 1.7 0 0 0 1 1.6 1.7 1.7 0 0 0 1.9-.3l.1-.1L19.8 7l-.1.1a1.7 1.7 0 0 0-.3 1.9 1.7 1.7 0 0 0 1.6 1h.2v4H21a1.7 1.7 0 0 0-1.6 1Z"/></svg>',
  sun: '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="4"/><path d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4"/></svg>',
  chevron: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="m9 6 6 6-6 6"/></svg>',
  maximize: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M15 3h6v6M9 21H3v-6M21 3l-7 7M3 21l7-7"/></svg>',
  minimize: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 14h6v6M20 10h-6V4M14 10l7-7M3 21l7-7"/></svg>',
  moon: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M20.5 14.2A8.5 8.5 0 0 1 9.8 3.5 8.5 8.5 0 1 0 20.5 14.2Z"/></svg>'
};

icons.sessions = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 5h16v11H9l-5 4z"/><path d="M8 9h8M8 12h5"/></svg>';
icons.repositories = '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="6" cy="5" r="2"/><circle cx="6" cy="19" r="2"/><circle cx="18" cy="8" r="2"/><path d="M6 7v10M18 10c0 4-6 3-12 7"/></svg>';
icons.lane = '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="6" cy="6" r="2"/><circle cx="18" cy="18" r="2"/><path d="M6 8v2a4 4 0 0 0 4 4h4a4 4 0 0 1 4 4"/></svg>';
icons.output = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 3h8l4 4v14H6z"/><path d="M14 3v5h5M9 13h6M9 17h4"/></svg>';
icons.plus = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 5v14M5 12h14"/></svg>';
icons.search = '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="11" cy="11" r="7"/><path d="m20 20-4-4"/></svg>';

const railNav = {
  top: [["overview", "Cockpit", "home"], ["sessions", "Sessions", "sessions"], ["needs-you", "Needs you", "inbox", "3"], ["repositories", "Repositories", "repositories"], ["costs", "Costs", "costs"], ["optimization", "Optimization", "optimization"]],
  groups: [],
  bottom: [["settings", "Settings", "settings"]]
};
const railStateKey = "laneforge-mockup-rail-collapsed";

const laneSessions = [
  {
    id:"oauth-refresh", title:"OAuth refresh regression", agent:"Codex", repo:"api-gateway", branch:"codex/oauth-refresh", state:"Waiting for approval", stateClass:"waiting", context:"42%", cost:"$0.84", status:"needs", updated:1051,
    messages:[
      ["user","YOU · 10:42","Find the intermittent refresh failure. Keep the public contract unchanged."],
      ["agent","CODEX · 10:51","The UTC normalization fix is ready. Targeted tests pass."]
    ],
    tool:["18 targeted tests passed","OAuthRefreshTests · 8.4s"],
    approval:{ label:"COMMAND APPROVAL", title:"Run identity-provider integration tests?", detail:"dotnet test --filter OAuthRefresh", actions:["Deny","Allow once"] }
  },
  {
    id:"db-retry", title:"Harden database retries", agent:"Codex", repo:"api-gateway", branch:"codex/db-retry-policy", state:"Waiting for decision", stateClass:"waiting", context:"58%", cost:"$1.12", status:"needs", updated:1034,
    messages:[
      ["user","YOU · 10:18","Keep retries bounded and preserve the public provider error."],
      ["agent","CODEX · 10:34","The typed wrapper changes one public failure shape."]
    ],
    tool:["12 retry tests passed","RetryPolicyTests · 5.1s"],
    approval:{ label:"CONTRACT DECISION", title:"Which error remains public?", detail:"Provider error or typed RetryLimitExceeded", actions:["Inspect","Choose"] }
  },
  {
    id:"startup", title:"Reduce startup latency", agent:"Claude", repo:"laneforge", branch:"claude/startup-profiling", state:"Benchmarking", stateClass:"live", context:"67%", cost:"$3.18", status:"working", updated:1055,
    messages:[
      ["user","YOU · 09:54","Profile startup. Optimize only the measured bottleneck."],
      ["agent","CLAUDE · 10:26","Schema discovery runs twice during the first handshake."],
      ["agent","CLAUDE · NOW","Duplicate discovery is removed. Comparing cold-start samples now."]
    ],
    tool:["10 benchmark samples complete","2.34s → 1.61s warm start"]
  },
  {
    id:"website", title:"Build website showcase", agent:"Claude", repo:"website", branch:"claude/website-showcase", state:"Preview ready", stateClass:"live", context:"36%", cost:"$0.61", status:"done", updated:1012,
    messages:[
      ["user","YOU · 09:31","Build the showcase and preserve the product visual language."],
      ["agent","CLAUDE · 10:12","Responsive layout and dark mode are ready for review."]
    ],
    tool:["Preview deployment ready","3 routes · Lighthouse 96"]
  },
  {
    id:"cost-insights", title:"Polish cost insights", agent:"Codex", repo:"laneforge", branch:"codex/cost-insights", state:"Tests passed", stateClass:"live", context:"31%", cost:"$0.42", status:"done", updated:1029,
    messages:[
      ["user","YOU · 10:02","Make 7-day and 30-day ranges visually comparable."],
      ["agent","CODEX · 10:29","Both ranges now share fixed chart geometry and real datasets."]
    ],
    tool:["Responsive audit passed","15 pages · 3 widths · 0 issues"]
  },
  {
    id:"readme", title:"Update README showcase", agent:"Claude", repo:"laneforge", branch:"claude/readme-showcase", state:"Writing", stateClass:"live", context:"24%", cost:"$0.27", status:"working", updated:1037,
    messages:[
      ["user","YOU · 10:08","Explain the multi-agent workflow with one strong example."],
      ["agent","CLAUDE · 10:37","Drafting the cockpit walkthrough and installation section."]
    ],
    tool:["README assets inspected","4 mockups · install.sh verified"]
  }
];

function sessionsByRepo() {
  const repos = new Map();
  laneSessions.forEach((session) => {
    if (!repos.has(session.repo)) repos.set(session.repo, []);
    repos.get(session.repo).push(session);
  });
  return [...repos].map(([repo, sessions]) => ({ repo, sessions, needsYou: sessions.filter((session) => session.approval).length }));
}

function readCollapsedGroups() {
  try {
    const value = JSON.parse(localStorage.getItem(railStateKey) || "[]");
    return Array.isArray(value) ? value : [];
  } catch {
    return [];
  }
}

function writeCollapsedGroups(ids) {
  try { localStorage.setItem(railStateKey, JSON.stringify(ids)); } catch {}
}

function resolvedTheme() {
  return document.documentElement.dataset.theme || (matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light");
}

function updateThemeControls(theme) {
  document.querySelectorAll("[data-theme-toggle]").forEach((button) => {
    const icon = button.querySelector("[data-theme-icon]");
    const label = button.querySelector("[data-theme-label]");
    if (icon) icon.innerHTML = theme === "dark" ? icons.sun : icons.moon;
    if (label) label.textContent = theme === "dark" ? "Light" : "Dark";
    button.setAttribute("aria-label", theme === "dark" ? "Use light theme" : "Use dark theme");
  });
}

function syncPreviewPreferences() {
  const frame = document.getElementById("preview");
  if (!frame?.contentWindow) return;
  frame.contentWindow.postMessage({ type: "laneforge-preferences", ...currentLaneforgePreferences() }, "*");
}

function toggleTheme() {
  setLaneforgePreference("theme", resolvedTheme() === "dark" ? "light" : "dark");
}

class LaneforgeRail extends HTMLElement {
  connectedCallback() {
    const active = this.getAttribute("active") || "overview";
    this.className = "rail";
    const link = ([id, label, icon, count]) => `<a href="${id}.html" class="rail-link${id === active ? " active" : ""}"${id === active ? ' aria-current="page"' : ""} aria-label="${label}" data-tooltip="${label}">${icons[icon]}<span class="rail-label">${label}</span>${count ? `<span class="rail-repo-count" data-needs-you aria-label="${count} waiting">${count}</span>` : ""}</a>`;
    const openIds = railNav.groups.filter((group) => group.items.some(([page]) => page === active)).map((group) => group.id);
    let collapsed = readCollapsedGroups().filter((id) => !openIds.includes(id));
    writeCollapsedGroups(collapsed);
    const domId = (id) => `rail-group-${id.replace(":", "-")}`;
    const toggle = (id, label, className) => {
      const expanded = !collapsed.includes(id);
      return `<button type="button" class="${className} toggle-button" data-rail-group="${id}" data-rail-label="${label}" aria-expanded="${expanded}" aria-controls="${domId(id)}" data-tooltip="${expanded ? "Collapse" : "Expand"} ${label}">`;
    };
    const items = (id, label, html) => `<div class="rail-group-items" id="${domId(id)}" role="group" aria-label="${label}"${collapsed.includes(id) ? " hidden" : ""}>${html}</div>`;
    const groups = railNav.groups.map((group) => `<section class="rail-group rail-group-${group.id}">${toggle(group.id, group.label, "rail-group-toggle")}<span class="rail-group-label">${group.label}</span>${icons.chevron}</button>${items(group.id, group.label, group.items.map(link).join(""))}</section>`).join("");
    this.innerHTML = `<nav class="rail-nav" aria-label="Main">${railNav.top.map(link).join("")}${groups}</nav><div class="rail-bottom">${railNav.bottom.map(link).join("")}</div>`;
    this.querySelectorAll("[data-rail-group]").forEach((button) => button.addEventListener("click", () => {
      const id = button.dataset.railGroup;
      const label = button.dataset.railLabel;
      const expanded = button.getAttribute("aria-expanded") !== "true";
      button.setAttribute("aria-expanded", String(expanded));
      button.dataset.tooltip = `${expanded ? "Collapse" : "Expand"} ${label}`;
      document.getElementById(button.getAttribute("aria-controls")).hidden = !expanded;
      collapsed = expanded ? collapsed.filter((item) => item !== id) : [...new Set([...collapsed, id])];
      writeCollapsedGroups(collapsed);
    }));
  }
}
customElements.define("lf-rail", LaneforgeRail);

laneSessions.push(
  { id:"launch-brief", title:"Prepare launch brief", agent:"Claude", repo:"laneforge", branch:"output lane", state:"Ready to review", stateClass:"live", context:"29%", cost:"$0.73", status:"working", updated:1048, laneKind:"output", outputCount:4,
    messages:[["user","YOU · 10:11","Create the launch brief, diagrams, and a PDF handoff. Do not change the repository."],["agent","CLAUDE · 10:48","The brief and four reviewable outputs are ready."]], tool:["4 outputs ready","Markdown · PDF · 2 images"] },
  { id:"regex", title:"Try a regex for the log parser", agent:"Claude", repo:null, folder:"scratch", branch:"no branch", state:"Idle", stateClass:"", context:"12%", cost:"$0.08", status:"done", updated:990, kind:"observed",
    messages:[["user","YOU · 09:12","Write a regex that pulls request ids out of these logs."],["agent","CLAUDE · 09:14","Here is a pattern with a named group for the id."]], tool:["Ran 3 sample lines","3 matches"] }
);
laneSessions.find((session) => session.id === "readme").deleting = true;

const repoLanes = {
  "api-gateway": { path:"~/code/api-gateway", lanes:[{ id:"oauth-refresh", agent:"Codex", files:6, state:"Waiting for approval", risk:"high", overlaps:"db-retry-policy", updated:"now" }, { id:"db-retry-policy", agent:"Codex", files:7, state:"Waiting for decision", risk:"high", overlaps:"oauth-refresh", updated:"6m" }], conflicts:[["high","oauth-refresh","db-retry-policy","3 shared files"]] },
  "laneforge": { path:"~/code/laneforge", lanes:[{ id:"startup-profiling", agent:"Claude", files:9, state:"Benchmarking", risk:"low", overlaps:"cost-insights", updated:"now" }, { id:"cost-insights", agent:"Codex", files:5, state:"Tests passed", risk:"low", overlaps:"startup-profiling", updated:"26m" }, { id:"launch-brief", agent:"Claude", files:4, state:"Ready to review", risk:"clear", overlaps:"", updated:"7m", kind:"output" }, { id:"readme-showcase", agent:"Claude", files:4, state:"Writing", risk:"clear", overlaps:"", updated:"18m" }, { id:"settings-search", agent:"", files:0, state:"No changes yet", risk:"clear", overlaps:"", updated:"now" }], conflicts:[["low","startup-profiling","cost-insights","1 shared file"]] },
  "website": { path:"~/code/website", lanes:[{ id:"website-showcase", agent:"Claude", files:3, state:"Preview ready", risk:"clear", overlaps:"", updated:"43m" }], conflicts:[] }
};

const queryParam = (name) => new URLSearchParams(location.search).get(name);

function treeToggleBehavior(root) {
  root.querySelectorAll("[data-tree-toggle]").forEach((button) => button.addEventListener("click", () => {
    const expanded = button.getAttribute("aria-expanded") !== "true";
    button.setAttribute("aria-expanded", String(expanded));
    document.getElementById(button.getAttribute("aria-controls")).hidden = !expanded;
  }));
}

function treeGroup(id, header, body, expanded = true) {
  return `<div class="tree-group">${header(`<button type="button" class="tree-chevron toggle-button" data-tree-toggle aria-expanded="${expanded}" aria-controls="tree-${id}" aria-label="Expand or collapse">${icons.chevron}</button>`)}<div class="tree-items" id="tree-${id}" role="group"${expanded ? "" : " hidden"}>${body}</div></div>`;
}

function currentScope() {
  const requested = laneSessions.find((session) => session.id === queryParam("session"));
  return queryParam("scope") || (requested?.kind === "observed" ? "observed" : "managed");
}

function selectedSession() {
  const requested = laneSessions.find((session) => session.id === queryParam("session"));
  if (requested) return requested;
  const repo = queryParam("repo");
  const observed = currentScope() === "observed";
  const pool = laneSessions.filter((session) => (!repo || session.repo === repo) && (session.kind === "observed") === observed);
  return pool.find((session) => session.status === "working") || pool[0] || laneSessions[0];
}

class LaneforgeSessionTree extends HTMLElement {
  connectedCallback() {
    const repoFilter = queryParam("repo") || this.getAttribute("repo");
    const active = this.hasAttribute("empty") ? null : selectedSession().id;
    const scope = currentScope();
    const inRepo = laneSessions.filter((session) => !repoFilter || session.repo === repoFilter);
    const visible = inRepo.filter((session) => (session.kind === "observed") === (scope === "observed"));
    const groups = new Map();
    visible.forEach((session) => {
      const key = session.repo || session.folder;
      if (!groups.has(key)) groups.set(key, { name:key, folder:!session.repo, sessions:[] });
      groups.get(key).sessions.push(session);
    });
    const managed = inRepo.filter((session) => session.kind !== "observed").length;
    const observed = inRepo.length - managed;
    const item = (session) => `<a href="sessions.html?session=${session.id}${repoFilter ? `&repo=${repoFilter}` : ""}${scope === "observed" ? "&scope=observed" : ""}" class="tree-item${session.id === active ? " active" : ""}"${session.id === active ? ' aria-current="page"' : ""} data-tooltip="${session.title}${session.deleting ? " · deletes when the turn finishes" : ""}" data-context="${session.deleting ? "session-deleting" : "session"}"><i class="dot ${session.stateClass === "waiting" ? "waiting" : session.status === "done" ? "idle" : ""}" aria-hidden="true"></i><span${session.deleting ? ' class="deleting"' : ""}>${session.title}</span>${session.deleting ? '<small>deleting</small>' : ""}</a>`;
    const body = this.hasAttribute("empty") ? "" : [...groups.values()].map((group, index) => treeGroup(`s${index}`, (chevron) => `<div class="tree-group-row" data-context="${group.folder ? "folder" : "group"}"><span class="tree-group-name">${group.name}${group.folder ? ' <small>folder</small>' : ""}</span><span class="rail-repo-count"${group.sessions.some((session) => session.approval) ? " data-needs-you" : ""}>${group.sessions.length}</span>${chevron}</div>`, group.sessions.map(item).join(""))).join("");
    this.className = "tree-pane";
    this.setAttribute("aria-label", "Sessions");
    this.innerHTML = `<div class="tree-head"><select class="tree-scope" aria-label="Session scope" data-scope-switch><option${scope === "managed" ? " selected" : ""}>Managed (${this.hasAttribute("empty") ? 0 : managed})</option><option${scope === "observed" ? " selected" : ""}>Observed (${this.hasAttribute("empty") ? 0 : observed})</option><option>Archived (${this.hasAttribute("empty") ? 0 : 4})</option></select><label class="tree-search">${icons.search}<input type="search" placeholder="Search sessions" aria-label="Search sessions"></label>${repoFilter ? `<a class="filter-chip" href="sessions.html" aria-label="Clear repository filter ${repoFilter}">${repoFilter} <span aria-hidden="true">✕</span></a>` : ""}</div><nav class="tree-body" aria-label="Session list">${body}</nav>`;
    treeToggleBehavior(this);
    this.querySelector("[data-scope-switch]").addEventListener("change", (event) => {
      const next = event.target.value.split(" ")[0].toLowerCase();
      if (next === scope || next === "archived") return;
      location.href = `sessions.html?scope=${next}${repoFilter ? `&repo=${repoFilter}` : ""}`;
    });
  }
}
customElements.define("lf-session-tree", LaneforgeSessionTree);

class LaneforgeRepoTree extends HTMLElement {
  connectedCallback() {
    const activeRepo = this.hasAttribute("overview") ? null : queryParam("repo") || this.getAttribute("repo");
    const activeLane = queryParam("lane") || this.getAttribute("lane");
    const body = Object.entries(repoLanes).map(([repo, data], index) => {
      const repoActive = repo === activeRepo && !activeLane;
      const lanes = data.lanes.map((lane) => {
        const isActive = repo === activeRepo && lane.id === activeLane;
        const page = lane.kind === "output" ? "output-lane.html" : "lane.html";
        const context = lane.kind === "output" ? "output-lane" : "lane";
        return `<a href="${page}?repo=${repo}&lane=${lane.id}" class="tree-item${isActive ? " active" : ""}"${isActive ? ' aria-current="page"' : ""} data-tooltip="${lane.id}${lane.kind === "output" ? " · output lane" : ""}" data-context="${context}">${lane.kind === "output" ? icons.output : icons.lane}<span>${lane.id}</span><small>${lane.files}</small></a>`;
      }).join("");
      return treeGroup(`r${index}`, (chevron) => `<div class="tree-group-row${repoActive ? " active" : ""}" data-context="repository"><a class="tree-group-name" href="repository.html?repo=${repo}"${repoActive ? ' aria-current="page"' : ""}>${repo}</a><span class="rail-repo-count">${data.lanes.length}</span>${chevron}</div>`, `${lanes}<a href="repository.html?repo=${repo}#new-lane" class="tree-item tree-add">${icons.plus}<span>New lane…</span></a>`, repo === activeRepo || this.hasAttribute("overview"));
    }).join("");
    this.className = "tree-pane";
    this.setAttribute("aria-label", "Repositories");
    this.innerHTML = `<div class="tree-head"><label class="tree-search">${icons.search}<input type="search" placeholder="Search repositories" aria-label="Search repositories"></label></div><nav class="tree-body" aria-label="Repository list">${body}</nav><a class="tree-footer" href="repositories.html">${icons.plus}<span>Add repository…</span></a>`;
    treeToggleBehavior(this);
  }
}
customElements.define("lf-repo-tree", LaneforgeRepoTree);

function sessionDetailHtml(session) {
  const where = session.repo ? `${session.repo} · ${session.branch}` : `${session.folder} folder · observed`;
  const messages = session.messages.map(([who, time, text]) => `<article class="message${who === "user" ? " user" : ""}"><small>${time}</small><p>${text}</p></article>`).join("");
  const approval = session.approval ? `<div class="card accent"><span class="eyebrow">${session.approval.label}</span><strong style="display:block;margin-top:6px">${session.approval.title}</strong><p class="subtle"><code>${session.approval.detail}</code></p><div class="actions" style="margin-top:10px">${session.approval.actions.map((action, index) => `<button class="${index === session.approval.actions.length - 1 ? "primary" : ""}">${action}</button>`).join("")}</div></div>` : "";
  return `<header class="topbar"><div><h2>${session.title}</h2><p>${session.agent} · ${where} · ${session.state}</p></div><div class="actions"><span class="subtle">${session.context} context · ${session.cost}</span>${session.kind === "observed" ? "" : '<button class="quiet-danger topbar-stop">Stop</button><span class="split-button"><button type="button" data-open-dialog="create-pr">Create pull request</button><button type="button" class="split-caret" data-menu="git-split" aria-label="More merge options">▾</button></span>'}</div></header><div class="thread">${messages}<div class="tool-call"><strong>${session.tool[0]}</strong><br><small>${session.tool[1]}</small></div>${approval}</div><div class="composer"><textarea aria-label="Message agent" placeholder="Message the agent"></textarea><div class="actions" style="justify-content:space-between"><div class="composer-tools"><select class="composer-select" aria-label="Permission mode"><option>Accept edits</option><option>Ask first</option><option>Read only</option></select></div><button class="primary" type="button">Send ↑</button></div></div>`;
}

function repoRadarHtml(repo, layout) {
  const data = repoLanes[repo];
  const conflicts = data.conflicts.map(([risk, a, b, shared]) => `<details class="conflict ${risk}"><summary class="disclosure"><span class="risk-tag ${risk}">${risk === "high" ? "High" : "Low"}</span><span class="conflict-pair"><strong>${a}</strong><span aria-label="overlaps with">↔</span><strong>${b}</strong></span><small>${shared}</small>${icons.chevron}</summary><div class="conflict-body"><p>Whichever lane merges second has to reconcile these changes.</p><div class="actions"><a class="button" href="lane.html?repo=${repo}&lane=${a}">Open diff</a></div></div></details>`).join("");
  const map = `<div class="card map" data-radar-view="map">${data.lanes.map((lane) => `<a class="lane risk ${lane.risk}${lane.kind === "output" ? " output" : ""}" href="${lane.kind === "output" ? "output-lane.html" : "lane.html"}?repo=${repo}&lane=${lane.id}"><strong>${lane.id}</strong><small>${lane.kind === "output" ? "Output" : lane.agent || "No agent"} · ${lane.files} files · ${lane.state.toLowerCase()}</small>${lane.overlaps ? `<span class="lane-overlap">↔ ${lane.overlaps}</span>` : ""}</a>`).join("")}</div>`;
  const list = `<div class="card radar-list" data-radar-view="list" hidden><div class="radar-table-scroll"><table class="radar-table"><thead><tr><th>Lane</th><th>Agent</th><th>Files</th><th>State</th><th>Overlaps with</th><th>Updated</th></tr></thead><tbody>${data.lanes.map((lane) => `<tr><td><strong>${lane.id}</strong><small class="mono">${lane.kind === "output" ? "Output lane" : `lf/${lane.id}`}</small></td><td>${lane.agent || "—"}</td><td>${lane.files}</td><td>${lane.state}</td><td>${lane.kind === "output" ? "Not applicable" : lane.overlaps ? `<span class="risk-tag ${lane.risk}">${lane.risk === "high" ? "High" : "Low"}</span>${lane.overlaps}` : "—"}</td><td>${lane.updated}</td></tr>`).join("")}</tbody></table></div></div>`;
  return `<div class="radar-repo-body">${conflicts}${map}${list}</div>`;
}

class LaneforgeSessionDetail extends HTMLElement {
  connectedCallback() {
    this.className = "detail-pane";
    this.innerHTML = sessionDetailHtml(selectedSession());
  }
}
customElements.define("lf-session-detail", LaneforgeSessionDetail);

class LaneforgeRepoDetail extends HTMLElement {
  connectedCallback() {
    this.className = "detail-pane";
    const toolbar = '<div class="segmented" aria-label="Lanes view"><span class="active">Map</span><span>List</span></div>';
    if (this.hasAttribute("overview")) {
      const repos = Object.keys(repoLanes);
      const lanes = repos.reduce((sum, repo) => sum + repoLanes[repo].lanes.length, 0);
      const sections = repos.map((repo) => `<section class="radar-repo"><div class="repo-group-toggle"><strong><a href="repository.html?repo=${repo}">${repo}</a></strong><small>${repoLanes[repo].lanes.length} lanes</small>${repoLanes[repo].conflicts.length ? `<span class="risk-tag ${repoLanes[repo].conflicts[0][0]}">${repoLanes[repo].conflicts.length} conflict</span>` : '<span class="risk-tag clear">Clear</span>'}</div>${repoRadarHtml(repo)}</section>`).join("");
      this.innerHTML = `<header class="topbar"><div><h2>Repositories</h2><p>${repos.length} repositories · ${lanes} lanes · updated now</p></div><div class="actions">${toolbar}</div></header><div class="page radar-page"><div class="page-toolbar"><div class="risk-summary" aria-label="Overlap summary"><span class="risk-chip high"><i></i>1 high risk</span><span class="risk-chip low"><i></i>1 low risk</span><span class="risk-chip clear"><i></i>2 lanes clear</span></div></div>${sections}</div>`;
      return;
    }
    const repo = queryParam("repo") || this.getAttribute("repo");
    const data = repoLanes[repo];
    const sessions = laneSessions.filter((session) => session.repo === repo).length;
    this.innerHTML = `<header class="topbar"><div><h2>${repo}</h2><p>${data.path} · based on main · ${data.lanes.length} lanes · <a href="sessions.html?repo=${repo}">${sessions} sessions →</a></p></div><div class="actions">${toolbar}<a class="button primary" href="repository.html?repo=${repo}#new-lane">New lane</a></div></header><div class="page radar-page"><div class="page-toolbar"><div class="risk-summary" aria-label="Overlap summary">${data.conflicts.length ? `<span class="risk-chip ${data.conflicts[0][0]}"><i></i>${data.conflicts.length} ${data.conflicts[0][0]} risk</span>` : ""}<span class="risk-chip clear"><i></i>${data.lanes.filter((lane) => lane.risk === "clear").length} lanes clear</span></div></div>${repoRadarHtml(repo)}</div>`;
  }
}
customElements.define("lf-repo-detail", LaneforgeRepoDetail);

const contextMenus = {
  session: [["Open"], ["Stop"], ["Archive"], ["-"], ["Delete…", "danger", "delete-session"]],
  "session-deleting": [["Open"], ["-"], ["Cancel deletion"]],
  group: [["Archive all…", "", "archive-sessions"], ["-"], ["Delete all…", "danger", "delete-sessions"]],
  folder: [["Add as repository…"], ["Archive all…", "", "archive-sessions"], ["-"], ["Delete all…", "danger", "delete-sessions"]],
  repository: [["New lane…", "", "new-lane"], ["Show sessions"], ["-"], ["Remove repository…", "danger"]],
  lane: [["Open diff"], ["Start agent…"], ["Open in editor"], ["-"], ["Remove lane…", "danger"]],
  "output-lane": [["Open outputs"], ["Continue agent…"], ["Export…"], ["-"], ["Delete output lane…", "danger"]],
  "git-split": [["Create pull request…", "", "create-pr"], ["Merge locally into main…", "", "merge-local"]],
  "merge-pr-split": [["Merge pull request…", "", "merge-pr"], ["Squash and merge…", "", "merge-pr"], ["Rebase and merge…", "", "merge-pr"], ["-"], ["Open on GitHub"]],
  "lane-more": [["Open in editor"], ["Discard changes…", "danger"], ["-"], ["Remove lane…", "danger"]]
};

document.addEventListener("click", (event) => {
  const trigger = event.target.closest?.("[data-menu]");
  if (!trigger) return;
  event.stopPropagation();
  const rect = trigger.getBoundingClientRect();
  contextMenu.innerHTML = contextMenus[trigger.dataset.menu].map(([label, tone, dialog]) => label === "-" ? '<hr>' : `<button type="button" role="menuitem" class="${tone || ""}"${dialog ? ` data-open-dialog="${dialog}"` : ""}>${label}</button>`).join("");
  if (!contextMenu.isConnected) document.body.append(contextMenu);
  contextMenu.hidden = false;
  contextMenu.style.left = `${Math.max(8, rect.right - 200)}px`;
  contextMenu.style.top = `${rect.bottom + 4}px`;
}, true);

const contextMenu = document.createElement("div");
contextMenu.className = "context-menu";
contextMenu.setAttribute("role", "menu");
contextMenu.hidden = true;

const laneCheckbox = (label) => `<label class="check-row"><input type="checkbox"> <span>${label}</span></label>`;
const uncommittedFiles = ["Host/RuntimeResolver.cs", "Host/CapabilityProbe.cs", "Host/StartupMetrics.cs", "tests/RuntimeResolverTests.cs"];
const commitStep = () => `<div class="commit-step"><span class="eyebrow">4 UNCOMMITTED FILES</span>${uncommittedFiles.map((file) => `<label class="check-row"><input type="checkbox" checked> <code>${file}</code></label>`).join("")}<label class="field">Commit message<input value="Reduce startup latency"></label></div>`;
const dialogShell =(title, intro, body, actions) => `<form method="dialog"><div class="sheet-head"><div><h2>${title}</h2>${intro ? `<p>${intro}</p>` : ""}</div><button class="ghost" value="cancel" aria-label="Close">✕</button></div><div class="form-stack">${body}</div><div class="actions modal-actions">${actions}</div></form>`;
const dialogTemplates = {
  "new-lane": () => dialogShell(`New lane in ${queryParam("repo") || "laneforge"}`, "Choose a branch lane for code changes or an output lane for files that stay outside Git.", `<label class="field">Lane type<select><option>Branch lane</option><option>Output lane</option></select><small>Output lanes get a read-only snapshot of the base branch and a separate writable output folder.</small></label><label class="field">Lane name<input value="settings-search"></label><label class="field">Base branch<select><option>main</option><option>release/1.0</option></select></label>`, '<button class="ghost" value="cancel">Cancel</button><button value="agent">Create and start agent</button><button class="primary" value="create">Create lane</button>'),
  "delete-session": () => dialogShell("Delete “Reduce startup latency”?", "This removes the session from Laneforge and from Claude Code, including its transcript and attachments. You can't undo this.", `<div class="card soft"><strong>The session is running</strong><p class="subtle">It's deleted when the current turn finishes. You can cancel until then.</p></div>${laneCheckbox("Also remove lane <code>lf/startup-profiling</code> and its worktree")}`, '<button class="ghost" value="cancel">Cancel</button><button class="danger" value="delete">Delete when finished</button>'),
  "delete-sessions": () => dialogShell("Delete 3 sessions in laneforge?", "This removes them from Laneforge, Claude Code, and Codex, including transcripts and attachments. You can't undo this.", `<div class="card soft"><strong>2 are running</strong><p class="subtle">They're deleted when they finish. The other one is deleted now.</p></div>${laneCheckbox("Also remove their lanes (3) and worktrees")}`, '<button class="ghost" value="cancel">Cancel</button><button class="danger" value="delete">Delete 3 sessions</button>'),
  "create-pr": () => dialogShell("Create pull request", "From <code>lf/startup-profiling</code> into <code>main</code> on GitHub.", `${commitStep("Commit and create pull request")}<label class="field">Title<input value="Reduce startup latency"></label><label class="field">Description<textarea>Caches schema discovery so it runs once per start.

- Cold start 2.34s → 1.08s
- Regression test for capability rebuild after a version change</textarea></label><label class="check-row"><input type="checkbox"> <span>Create as draft</span></label>`, '<button class="ghost" value="cancel">Cancel</button><button class="primary" value="create">Commit and create pull request</button>'),
  "merge-local": () => dialogShell("Merge into main", "Merges <code>lf/startup-profiling</code> into your local <code>main</code>. Nothing is pushed.", `${commitStep()}<div class="card soft"><strong>Up to date with main</strong><p class="subtle">No conflicts expected. If main moves first, run Update from base in the lane.</p></div>${laneCheckbox("Remove lane <code>lf/startup-profiling</code> and its worktree after merging")}`, '<button class="ghost" value="cancel">Cancel</button><button class="primary" value="merge">Commit and merge</button>'),
  "merge-pr": () => dialogShell("Merge pull request #81", "All checks passed · 1 approval · no conflicts with main.", `<label class="field">Merge method<select><option>Squash and merge</option><option>Create a merge commit</option><option>Rebase and merge</option></select></label>${laneCheckbox("Delete the branch on GitHub")}${laneCheckbox("Remove lane <code>lf/startup-profiling</code> and its worktree")}`, '<button class="ghost" value="cancel">Cancel</button><button class="primary" value="merge">Squash and merge</button>'),
  "conflicts": () => dialogShell("main conflicts with this lane", "Updating <code>lf/startup-profiling</code> from <code>main</code> stopped at 2 conflicting files. Nothing was changed yet.", '<ul class="file-list"><li><code>Host/RuntimeResolver.cs</code></li><li><code>Host/StartupMetrics.cs</code></li></ul><div class="card soft"><strong>Ask the agent</strong><p class="subtle">Continues “Reduce startup latency” with a prompt to merge main and resolve these files. You review the result in Changes.</p></div><div class="card soft"><strong>Resolve in your editor</strong><p class="subtle">Leaves the merge in progress in the lane and opens it in Rider. Main stays untouched.</p></div>', '<button class="ghost" value="cancel">Cancel</button><button value="editor">Open in Rider</button><button class="primary" value="agent">Ask the agent</button>'),
  "discard": () => dialogShell("Discard 1 change?", "Restores <code>Host/StartupMetrics.cs</code> to the last commit. You can't undo this.", "", '<button class="ghost" value="cancel">Cancel</button><button class="danger" value="discard">Discard</button>'),
  "archive-sessions": () => dialogShell("Archive 3 sessions in laneforge?", "They move to the Archived tab and stay in Claude Code and Codex. You can unarchive them anytime.", '<p class="subtle">2 running sessions are skipped. Stop them first to archive them.</p>', '<button class="ghost" value="cancel">Cancel</button><button class="primary" value="archive">Archive 1 session</button>')
};

function openDialog(name) {
  const template = dialogTemplates[name];
  if (!template) return;
  let dialog = document.querySelector(`[data-dialog="${name}"]`);
  if (!dialog) {
    dialog = document.createElement("dialog");
    dialog.className = "new-agent-dialog lf-dialog";
    dialog.dataset.dialog = name;
    dialog.innerHTML = template();
    dialog.addEventListener("click", (event) => { if (event.target === dialog) dialog.close(); });
    document.body.append(dialog);
  }
  dialog.showModal();
}

document.addEventListener("contextmenu", (event) => {
  const target = event.target.closest?.("[data-context]");
  if (!target) return;
  event.preventDefault();
  const items = contextMenus[target.dataset.context];
  contextMenu.innerHTML = items.map(([label, tone, dialog]) => label === "-" ? '<hr>' : `<button type="button" role="menuitem" class="${tone || ""}"${dialog ? ` data-open-dialog="${dialog}"` : ""}>${label}</button>`).join("");
  if (!contextMenu.isConnected) document.body.append(contextMenu);
  contextMenu.hidden = false;
  contextMenu.style.left = `${event.clientX}px`;
  contextMenu.style.top = `${event.clientY}px`;
  contextMenu.querySelector("button")?.focus();
});
document.addEventListener("click", (event) => {
  const opener = event.target.closest?.("[data-open-dialog]");
  if (!contextMenu.contains(event.target) || opener) contextMenu.hidden = true;
  if (opener) openDialog(opener.dataset.openDialog);
});
document.addEventListener("keydown", (event) => { if (event.key === "Escape") contextMenu.hidden = true; });
addEventListener("load", () => {
  const name = location.hash.slice(1);
  if (name) requestAnimationFrame(() => openDialog(name));
});

document.querySelectorAll(".topbar").forEach((topbar) => {
  const theme = resolvedTheme();
  const button = document.createElement("button");
  button.type = "button";
  button.className = "topbar-theme";
  button.dataset.themeToggle = "";
  button.dataset.tooltip = "Toggle theme";
  button.setAttribute("aria-label", theme === "dark" ? "Use light theme" : "Use dark theme");
  button.innerHTML = `<span data-theme-icon aria-hidden="true">${theme === "dark" ? icons.sun : icons.moon}</span>`;
  button.addEventListener("click", toggleTheme);
  topbar.append(button);
});

document.querySelectorAll(".segmented").forEach((group, groupIndex) => {
  group.setAttribute("role", "group");
  if (!group.getAttribute("aria-label")) group.setAttribute("aria-label", `View option ${groupIndex + 1}`);
  [...group.children].forEach((item) => {
    const button = document.createElement("button");
    button.type = "button";
    button.className = item.className;
    button.textContent = item.textContent;
    button.setAttribute("aria-pressed", String(item.classList.contains("active")));
    item.replaceWith(button);
  });
  const buttons = [...group.querySelectorAll("button")];
  const select = (selected) => {
    buttons.forEach((button) => {
      const active = button === selected;
      button.classList.toggle("active", active);
      button.setAttribute("aria-pressed", String(active));
    });
    group.dataset.value = selected.textContent.trim();
    const radarViews = [...document.querySelectorAll("[data-radar-view]")];
    if (radarViews.length && buttons.some((button) => button.textContent.trim() === "Map")) {
      radarViews.forEach((view) => { view.hidden = view.dataset.radarView.toLowerCase() !== group.dataset.value.toLowerCase(); });
    }
    group.dispatchEvent(new CustomEvent("change", { detail: { value: group.dataset.value } }));
  };
  buttons.forEach((button) => button.addEventListener("click", () => select(button)));
  const initial = buttons.find((button) => button.classList.contains("active")) || buttons[0];
  if (initial) select(initial);
});

function openNewAgentDialog() {
  let dialog = document.querySelector("[data-new-agent-dialog]");
  if (!dialog) {
    dialog = document.createElement("dialog");
    dialog.className = "new-agent-dialog";
    dialog.dataset.newAgentDialog = "";
    dialog.innerHTML = `<form method="dialog"><div class="sheet-head"><div><h2>New agent</h2><p>Give one agent one clear engineering outcome.</p></div><button class="ghost" value="cancel" aria-label="Close">✕</button></div><div class="form-stack"><label class="field">Task<textarea>Investigate the intermittent OAuth refresh failure, add a regression test, and prepare the fix for review.</textarea></label><div class="new-agent-grid"><label class="field">Agent<select><option>Codex</option><option>Claude</option></select></label><label class="field">Repository<select><option>laneforge</option><option>website</option><option>api-gateway</option></select></label><label class="field">Base branch<select><option>main</option><option>release/1.0</option><option>develop</option></select></label><label class="field">Permission mode<select><option>Accept edits</option><option>Ask before commands</option><option>Read only</option></select></label></div><div class="card soft new-agent-summary"><div><strong>Worktree isolation</strong><p class="subtle">Creates <code>codex/oauth-refresh-failure</code> from <code>main</code>.</p></div><span class="badge">Recommended</span></div></div><div class="actions modal-actions"><button class="ghost" value="cancel">Cancel</button><button class="primary" value="start">Start agent</button></div></form>`;
    dialog.addEventListener("click", (event) => { if (event.target === dialog) dialog.close("cancel"); });
    document.body.append(dialog);
  }
  dialog.showModal();
}

document.querySelectorAll('a[href="new-agent.html"]').forEach((link) => {
  link.addEventListener("click", (event) => { event.preventDefault(); openNewAgentDialog(); });
});
if (location.hash === "#new-agent") requestAnimationFrame(openNewAgentDialog);

const preferenceOptions = { palette: laneforgeThemes, uiFont: laneforgeUiFonts, codeFont: laneforgeCodeFonts };
document.querySelectorAll("select[data-preference]").forEach((select) => {
  const key = select.dataset.preference;
  if (!select.options.length) select.innerHTML = preferenceOptions[key].map(({ id, label }) => `<option value="${id}">${label}</option>`).join("");
  select.value = currentLaneforgePreferences()[key];
  select.addEventListener("change", () => setLaneforgePreference(key, select.value));
});
document.addEventListener("laneforge-preferences-change", (event) => {
  document.querySelectorAll("select[data-preference]").forEach((select) => { select.value = event.detail[select.dataset.preference]; });
});

if (document.body.classList.contains("catalog")) {
  const toggle = document.querySelector("[data-theme-toggle]");
  updateThemeControls(resolvedTheme());
  toggle.addEventListener("click", toggleTheme);
  window.addEventListener("message", (event) => {
    if (event.data?.type === "laneforge-preferences-ready") syncPreviewPreferences();
  });
}

const catalogNav = document.getElementById("catalog-nav");
if (catalogNav) {
  const frame = document.getElementById("preview");
  const title = document.getElementById("preview-title");
  const open = document.getElementById("open-page");
  const links = [...catalogNav.querySelectorAll("a")];
  const select = (link) => {
    links.forEach((item) => item.classList.toggle("active", item === link));
    frame.src = link.href;
    title.textContent = link.childNodes[0].textContent.trim();
    open.href = link.href;
    history.replaceState(null, "", `#${link.dataset.page}`);
  };
  frame.addEventListener("load", syncPreviewPreferences);
  links.forEach((link) => link.addEventListener("click", (event) => { event.preventDefault(); select(link); }));
  const initial = links.find((link) => link.dataset.page === location.hash.slice(1)) || links[0];
  select(initial);
}

const tooltip = document.createElement("div");
tooltip.className = "lf-tooltip";
tooltip.id = "lf-tooltip";
tooltip.setAttribute("role", "tooltip");
tooltip.hidden = true;
let tooltipTarget = null;
let tooltipPending = null;
let tooltipTimer = 0;
const tooltipObserver = new MutationObserver(() => placeTooltip());

function placeTooltip() {
  if (!tooltipTarget) return;
  const text = tooltipTarget.dataset.tooltip;
  if (!text || !tooltipTarget.isConnected) {
    hideTooltip();
    return;
  }
  tooltip.textContent = text;
  tooltip.hidden = false;
  const margin = 8;
  const rect = tooltipTarget.getBoundingClientRect();
  const tip = tooltip.getBoundingClientRect();
  const viewport = document.documentElement.clientWidth;
  const left = Math.min(Math.max(rect.left + rect.width / 2 - tip.width / 2, margin), viewport - tip.width - margin);
  const above = rect.top - tip.height - 6;
  tooltip.style.left = `${Math.round(left)}px`;
  tooltip.style.top = `${Math.round(above >= margin ? above : rect.bottom + 6)}px`;
}

function showTooltip(target, delay) {
  clearTimeout(tooltipTimer);
  if (tooltipTarget && tooltipTarget !== target) hideTooltip();
  tooltipPending = target;
  tooltipTimer = setTimeout(() => {
    tooltipPending = null;
    if (!tooltip.isConnected) document.body.append(tooltip);
    tooltipTarget = target;
    target.setAttribute("aria-describedby", tooltip.id);
    tooltipObserver.observe(target, { attributes: true, attributeFilter: ["data-tooltip"] });
    placeTooltip();
  }, delay);
}

function hideTooltip() {
  clearTimeout(tooltipTimer);
  tooltipPending = null;
  tooltipObserver.disconnect();
  tooltipTarget?.removeAttribute("aria-describedby");
  tooltipTarget = null;
  tooltip.hidden = true;
}

document.addEventListener("pointerover", (event) => {
  const target = event.target.closest?.("[data-tooltip]");
  if (target && target !== tooltipTarget && target !== tooltipPending) showTooltip(target, 400);
});
document.addEventListener("pointerout", (event) => {
  const target = event.target.closest?.("[data-tooltip]");
  if (target && !target.contains(event.relatedTarget)) hideTooltip();
});
document.addEventListener("focusin", (event) => {
  const target = event.target.closest?.("[data-tooltip]");
  if (target?.matches(":focus-visible")) showTooltip(target, 0);
});
document.addEventListener("focusout", hideTooltip);
document.addEventListener("pointerdown", hideTooltip, true);
document.addEventListener("keydown", (event) => { if (event.key === "Escape") hideTooltip(); });
addEventListener("scroll", hideTooltip, true);
addEventListener("resize", hideTooltip);
