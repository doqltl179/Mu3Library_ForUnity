---
owns: "Which files agentkit generates for each AI tool, how roles and tiers map onto tool features, and known tool behaviors that shape the adapters"
volatility: volatile
reviewed: 2026-10-09
sources: ["https://code.claude.com/docs/en/sub-agents", "https://code.claude.com/docs/en/tools-reference", "https://code.claude.com/docs/en/mcp", "https://code.claude.com/docs/en/skills", "https://code.claude.com/docs/en/memory", "https://docs.github.com/en/copilot/reference/custom-agents-configuration", "https://code.visualstudio.com/docs/agents/reference/tools-reference", "https://code.visualstudio.com/docs/agents/run/subagents", "https://learn.chatgpt.com/docs/build-skills", "https://learn.chatgpt.com/docs/agent-configuration/subagents", "https://agents.md"]
---

# Tool Adapters

Every AI tool reads a different file layout. `agentkit.py sync` renders the same sources into each layout selected by `tools.targets`. The adapter table in `tools/agentkit.py` is the single owner of these mappings; the table below is generated from it.

## When

- choosing `tools.targets` for a project,
- a tool changed where or how it reads instructions, agents, skills, or rules.

## Route Away When

- tracking tool releases: [tech-radar.md](../evolution/tech-radar.md),
- changing an adapter: file an intake record per [change-intake.md](../evolution/change-intake.md), then edit `ADAPTERS` and the renderer in `tools/agentkit.py`.

## Generated Files

`AGENTS.md` (the startup page plus «This Project») and `.ai/generated/catalog.md` are generated for every project. Per tool:

<!-- agentkit:begin adapters -->
| Tool | Entry | Agents | Loaded into agents | Skills | Path-scoped stack rules |
|---|---|---|---|---|---|
| `claude` | `CLAUDE.md (imports AGENTS.md)` | `.claude/agents/{name}.md` | `CLAUDE.md` | `.claude/skills/{name}/` | `.claude/rules/stack-{id}.md (paths frontmatter)` |
| `codex` | `AGENTS.md (read natively)` | `.codex/agents/{name}.toml` | — | `.agents/skills/{name}/` | — |
| `copilot` | `.github/copilot-instructions.md (points to AGENTS.md)` | `.github/agents/{name}.agent.md` | — | `.github/skills/{name}/ (only when neither claude nor codex is a target; Copilot also reads their skill folders)` | `.github/instructions/stack-{id}.instructions.md (applyTo)` |
| `cursor` | `AGENTS.md (read natively)` | — | — | — | `.cursor/rules/stack-{id}.mdc (globs)` |
| `gemini` | `GEMINI.md (imports AGENTS.md)` | — | — | — | — |
<!-- agentkit:end adapters -->

## Unmanaged Instruction Files

Tools also load instruction files that agentkit did not generate. `sync` and `check` report every file in these locations that is neither generated nor listed in `tools.keep_unmanaged`, because it is loaded alongside the kit's files and can contradict them:

<!-- agentkit:begin surfaces -->
- `**/AGENTS.md`
- `**/CLAUDE.md`
- `**/GEMINI.md`
- `.cursorrules`
- `.windsurfrules`
- `.claude/agents/**`
- `.claude/commands/**`
- `.claude/rules/**`
- `.claude/skills/**`
- `.codex/agents/**`
- `.agents/skills/**`
- `.cursor/rules/**`
- `.github/copilot-instructions.md`
- `.github/agents/**`
- `.github/instructions/**`
- `.github/prompts/**`
- `.github/skills/**`
<!-- agentkit:end surfaces -->

## Mappings

| Kit concept | Rendering |
|---|---|
| Agent card + project binding | One agent file per tool, body = card (for `extends`, laid out per «Body Shape» in [agent-spec.md](../authoring/agent-spec.md)) + «Protocol» (the full text of «Role Protocol» in `delegation.md` and «Packet» in `handoff-contract.md`, and where «This Project» is) + binding |
| `access: read-only` | Claude: `tools` allows only `Read`, `Grep`, `Glob`, `Bash`, `PowerShell`, `WebFetch`, and `WebSearch`, so the role gets no edit tool and no `Agent`, and dispatches no subagent, built-in ones included; it also gets no MCP or app-injected tool, `Skill`, or `ToolSearch`, whose definitions an inheriting agent carries into every dispatch, and opens a skill's `SKILL.md` from the catalog instead. `orchestrator`, and a card that extends it, gets `disallowedTools` with the edit tools only, since a session started from its file takes the file's tool limits («Tool Notes») · Copilot: `tools` limited to read, search, execute, web, plus the `agent` alias only for `orchestrator` and a card that extends it, so no other role's file allows invoking a custom agent · Codex: an «Access» section in `developer_instructions` asks the agent not to change files, since an agent file cannot set its own sandbox («Tool Notes») · `tools.claude` and `tools.copilot` in the card's `[bindings.<agent>]` append tools to its Claude and Copilot lists, such as an MCP server's (`mcp__<server>__*` on Claude, `<server>/*` on Copilot), including one from a server that the host app or the user's account adds and no project file lists («Tool Notes»); `check` warns when a file has no list to append to, and reports as an error an entry that names or matches an edit tool, or a dispatch tool outside `orchestrator` and a card that extends it («Tool Notes») |
| `tier` | `model` set only when the profile maps the tier in `[models.<tool>]` |
| Skill | Folder copied with frontmatter reduced to `name` and `description` |
| Stack pack + paths | Path-scoped rule file (`stack-<id>`) where the tool supports one; otherwise reachable through bindings and the catalog |
| Project rule page with `applies_to` | Path-scoped rule file (`project-<page>`), rendered the same way |
| `project.guardrails` | A «Project Rules» list in `AGENTS.md` «This Project» |
| Links | Rewritten to project-root-relative paths; links inside a skill folder stay relative |

## Tool Notes

Facts as of 2026-10-09, per the sources above:

- Claude Code reads `CLAUDE.md`, and reads `AGENTS.md` only when no `CLAUDE.md` exists, so the generated `CLAUDE.md` imports `AGENTS.md`. It loads `CLAUDE.md` and `AGENTS.md` files from subdirectories when it reads files there, which is why the kit is installed as a copy without its own entry files.
- Claude Code starts a rendered agent with the `CLAUDE.md` files the main session loads, `AGENTS.md` import included (checked 2026-11-29), so its agent files say `AGENTS.md` is loaded. The Codex and Copilot docs do not say whether their agents start with `AGENTS.md`, so their agent files only name it («Loaded into agents» above).
- Claude Code reads project skills from `.claude/skills/` only, and path-scoped rules from `.claude/rules/` with a `paths` list.
- Codex reads `AGENTS.md`, skills from `.agents/skills/` between the working directory and the repository root, and custom agents from `.codex/agents/*.toml` (`name`, `description`, `developer_instructions`). An agent file may also set model, feature, and skill keys, but other session settings in it, `sandbox_mode` and `approval_policy` included, do not override the parent: a subagent inherits the parent turn's sandbox and approval settings, and instructions can ask it to avoid edits without creating a read-only sandbox (checked 2026-11-29).
- Copilot reads `.github/copilot-instructions.md`, `AGENTS.md`, custom agents from `.github/agents/*.agent.md`, path-scoped instructions with `applyTo`, and skills from `.github/skills/`, `.claude/skills/`, and `.agents/skills/`; agentkit renders `.github/skills/` only when no other skill folder is rendered, to avoid duplicates.
- Cursor reads `AGENTS.md` and `.cursor/rules/*.mdc`; Gemini CLI reads `GEMINI.md`, which imports `AGENTS.md`.
- Claude Code can fork the conversation into a subagent that keeps the parent's system prompt, tools, and model, so a card's `tools`, `disallowedTools`, and `model` do not apply to a fork. Forks are on by default. A project stops forks only with `"Agent(fork)"` in `permissions.deny`, or turns fork mode itself off with the environment variable `CLAUDE_CODE_FORK_SUBAGENT=0` (checked 2026-11-29). The kit never forks («Running An Owner» in [delegation.md](../operating-model/delegation.md)). The Codex and Copilot docs describe no fork.
- Claude Code lets a subagent dispatch subagents of its own, by default down to three layers below the main conversation; `CLAUDE_CODE_MAX_SUBAGENT_SPAWN_DEPTH` sets the depth, and `1` turns nesting off. In an interactive terminal session only the top-level subagent's summary returns to the main conversation, and no subagent gets `AskUserQuestion`. A Copilot custom agent can invoke another custom agent through the `agent` tool alias, with no depth limit documented; the Codex docs do not say whether a subagent can dispatch further (all checked 2026-11-29). A Claude Code subagent whose file leaves `Agent` out of `tools` or lists it in `disallowedTools` dispatches none, and an `Agent(<type>)` list in a subagent file is ignored, so the file cannot allow only some types; a session started from an agent file (`claude --agent <name>`) takes that file's tool limits for the main conversation, which is why `orchestrator` keeps `Agent` («Mappings»). Likewise, a Copilot user can pick a custom agent as the main chat agent unless its file sets `user-invocable: false`, and the file's `tools` list filters the tools that agent gets, so the Copilot `orchestrator` file lists `agent`; the Codex docs list no agent-file key that turns dispatch off (both checked 2026-11-29). The kit dispatches owners only from the main session either way («Running An Owner» and step 7 of «Role Protocol» in delegation.md).
- A Claude Code agent file's `tools` list grants only the tools it names: a listed tool the session lacks, or does not give subagents, is not granted, and a file none of whose entries resolves to a tool usually fails to launch. `PowerShell` is on by default only on Windows, and not in every Windows setup; on Linux, macOS, and WSL it is opt-in (`CLAUDE_CODE_USE_POWERSHELL_TOOL=1` with PowerShell 7 or later). So the rendered read-only list names both shells and the role keeps `Bash` where `PowerShell` is off. On macOS, Linux, and WSL, Claude Code also leaves `Glob` and `Grep` out of the default tool set and searches with `find` and `grep` through `Bash`; a subagent gets them back only when it lists them and leaves out `Bash`, so there the read-only list's `Glob` and `Grep` grant nothing and the role searches through `Bash`. MCP tools can be listed per server (`mcp__<server>__*`), including servers that no project file lists because the host app or the user's account adds them: a Claude desktop session on Windows had the app's own servers, such as `claude-artifacts`, whose `mcp__claude-artifacts__read_artifact` reads a claude.ai artifact, and the connectors the user had connected on claude.ai; whether a subagent whose `tools` list names one of their tools receives it was not checked. In auto mode, a subagent the Agent tool runs locally, other than a fork, also gets `SubagentHandback`, the tool that hands its result back, even when `tools` leaves it out. The docs do not say whether a subagent without `Skill` or `ToolSearch` still receives the skill listing or the deferred-tool list. In a Claude desktop session on Windows, built-in agents with a `tools` list received neither and called a listed `WebFetch` without `ToolSearch`, while a read-only card that inherited every other tool received both, about 57,000 characters, at the start of every dispatch (all checked 2026-12-06).
- An edit or dispatch tool can go by several names. Claude Code renamed `Task` to `Agent` and still accepts `Task(...)` for it, and its `Workflow` tool runs a script that orchestrates subagents. Copilot's aliases are case-insensitive and it ignores names it does not recognize; its `edit` alias also stands for `Edit`, `MultiEdit`, `Write`, and `NotebookEdit`, `agent` for `custom-agent` and `Task`, and `*` enables every tool. VS Code, which reads the same `.github/agents/*.agent.md` files, names the tools of its Local harness (deprecated, to be removed in February 2027) `<tool set>/<tool>`, such as `edit/editFiles` and `agent/runSubagent`, and a Local coordinator needs the `agent` tool set in `tools` to run subagents; its Copilot harness delegates with the native `task` tool instead. `check` also blocks the bare name `runSubagent`, which the docs give that Local tool. So `check` reads each `tools.<tool>` entry of a read-only role's binding, and the tool set before its first `/`, as a glob, and matches it, ignoring case, against these names of the edit tools and, unless the role dispatches, the dispatch tools (`BINDING_DENIED` in `tools/agentkit.py`). Claude Code and VS Code keep adding tools, so the list holds the names the docs gave on the date checked (checked 2026-12-06).
- A Claude Code agent file's `tools` list keeps out the MCP tools it does not name, but not the instructions MCP servers send. In a Claude desktop session on Windows, every subagent that sent a second request received the session's MCP server instructions as a system message from that request on, read-only cards and built-in agents with no MCP tool included: about 9,000 characters for three servers. The servers were the ones the session had connected at the time, whatever the agent, except one whose instructions reached only agents that inherit MCP tools. The docs name no agent-file field that drops an inherited server or its instructions: `mcpServers` only adds servers, and `omitClaudeMd` drops only instruction files such as `CLAUDE.md`. Every documented way to turn a server off reaches at least the whole session, the main conversation included, never one subagent: the per-project `/mcp` toggle, `deniedMcpServers`, and, for the claude.ai connectors Claude Code fetches itself, `disableClaudeAiConnectors`. In the desktop app's local and SSH sessions no MCP setting reaches claude.ai connectors; a user keeps one out by disconnecting it on claude.ai. So the kit renders none of these and leaves the choice to the user (all checked 2026-12-06).
- Skill and agent descriptions are what tools match requests against: keep the trigger first.
