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

const railNav = {
  top: [["overview", "Cockpit", "home"]],
  groups: [
    { id: "agents", label: "Agents", items: [["agents", "Agents", "agents"], ["needs-you", "Needs you", "inbox", "3"], ["radar", "Radar", "radar"]] },
    { id: "repos", label: "Repositories", items: [] },
    { id: "usage", label: "Usage", items: [["costs", "Costs", "costs"], ["optimization", "Optimization", "optimization"]] }
  ],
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
    const link = ([id, label, icon, count]) => `<a href="${id}.html" class="rail-link${id === active ? (activeSession ? " contains-active" : " active") : ""}"${id === active && !activeSession ? ' aria-current="page"' : ""} aria-label="${label}" data-tooltip="${label}">${icons[icon]}<span class="rail-label">${label}</span>${count ? `<span class="rail-repo-count" data-needs-you aria-label="${count} waiting">${count}</span>` : ""}</a>`;
    const activeSession = (this.hasAttribute("session") && new URLSearchParams(location.search).get("session")) || this.getAttribute("session") || "";
    const activeRepo = laneSessions.find((session) => session.id === activeSession)?.repo;
    const sessionGroups = sessionsByRepo();
    const openIds = railNav.groups.filter((group) => group.items.some(([page]) => page === active)).map((group) => group.id);
    if (activeRepo) openIds.push("repos", `repo:${activeRepo}`);
    let collapsed = readCollapsedGroups().filter((id) => !openIds.includes(id));
    writeCollapsedGroups(collapsed);
    const domId = (id) => `rail-group-${id.replace(":", "-")}`;
    const toggle = (id, label, className) => {
      const expanded = !collapsed.includes(id);
      return `<button type="button" class="${className} toggle-button" data-rail-group="${id}" data-rail-label="${label}" aria-expanded="${expanded}" aria-controls="${domId(id)}" data-tooltip="${expanded ? "Collapse" : "Expand"} ${label}">`;
    };
    const items = (id, label, html) => `<div class="rail-group-items" id="${domId(id)}" role="group" aria-label="${label}"${collapsed.includes(id) ? " hidden" : ""}>${html}</div>`;
    const sessionLink = (session) => `<a href="agent-session.html?session=${session.id}" class="rail-session${session.id === activeSession ? " active" : ""}"${session.id === activeSession ? ' aria-current="page"' : ""} data-tooltip="${session.title}"><i class="dot ${session.stateClass === "waiting" ? "waiting" : ""}" aria-hidden="true"></i><span>${session.title}</span></a>`;
    const repoGroups = sessionGroups.map(({ repo, sessions, needsYou }) => `<div class="rail-repo">${toggle(`repo:${repo}`, repo, "rail-repo-toggle")}<span class="rail-repo-name">${repo}</span><span class="rail-repo-count"${needsYou ? ` data-needs-you aria-label="${sessions.length} sessions, ${needsYou} need you"` : ""}>${sessions.length}</span>${icons.chevron}</button>${items(`repo:${repo}`, repo, sessions.map(sessionLink).join(""))}</div>`).join("");
    const groups = railNav.groups.map((group) => `<section class="rail-group rail-group-${group.id}">${toggle(group.id, group.label, "rail-group-toggle")}<span class="rail-group-label">${group.label}</span>${icons.chevron}</button>${items(group.id, group.label, group.id === "repos" ? `<div class="rail-repos">${repoGroups}</div>` : group.items.map(link).join(""))}</section>`).join("");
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
