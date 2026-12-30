---
owns: "Skill schema and categories, the boundary between a skill, an agent, and a wiki page, and how a skill references policy"
volatility: evolving
reviewed: 2026-10-09
---

# Skill Spec

A skill is an executable procedure with a stable input and output: ordered steps any suitable owner can run. Skills hold order; the wiki holds rules.

## When

- adding or editing a skill (core or project-local),
- deciding whether a procedure belongs in a skill or a wiki page.

## Route Away When

- adding a skill step by step: the `kit-skill-add` skill,
- a role rather than a procedure: [agent-spec.md](agent-spec.md),
- a rule or policy: [page-spec.md](page-spec.md).

## Skill, Agent, or Page

| The thing is… | It is a… |
|---|---|
| Who decides and owns an artifact | Agent card |
| What must or must not be true | Wiki page (policy) |
| How to do a task, step by step, with inputs and outputs | Skill |

A skill links to the policy it applies instead of restating it. Example: `git-conflict-resolve` says "merge the base into the head per «Integrating Base Changes»"; it does not copy the rules.

Write a skill only for steps a model does not find by itself: this project's or the kit's own order, a tool's behavior, an outside service, or a point where the user decides. A general method, such as diagnosing a bug or writing a test, is no skill, however well it is described; a policy inside it goes to the page that owns the policy. When in doubt, run the task without the skill first, per «Calibration Procedure» in [model-calibration.md](../evolution/model-calibration.md).

## Categories

<!-- agentkit:table skill-categories -->
| Category | Covers |
|---|---|
| `git` | Local Git operations: branches, commits, conflicts |
| `github` | Hosting-platform operations: issues, pull requests, reviews on the platform. Inactive when `hosting.platform` is `"none"` |
| `code-change` | Procedures for a kind of code change, such as a dependency upgrade |
| `review` | Review procedures for each review lens |
| `docs` | Project documentation |
| `localization` | Translation and localization into other languages |
| `kit` | Creating, auditing, installing, updating, and evolving the kit and its overlay |
| `planning` | Decomposition, plans, settling open decisions, onboarding to a codebase |
| `product` | Requirements and specification work, and judging content ideas before adoption |
| `release` | Versioning and release execution |
| `ops` | CI and operational diagnosis |
| `art` | Making artwork for games and other products, such as 3D models and their textures |

## Frontmatter

Write values per «Frontmatter Form» in [README.md](README.md).

| Field | Required | Rule |
|---|---|---|
| `name` | yes | Lowercase kebab-case, ≤ 64 chars, equal to the folder name, unique across core and project. Prefix `git-`, `github-`, or `kit-` for those categories |
| `description` | yes | ≤ 600 chars. What it does, then "Use when …". Tools match requests against this text, but some leave it out of their skill list («Tool Notes» in [tool-adapters.md](../integration/tool-adapters.md)) |
| `category` | yes | A value from «Categories» |
| `volatility` | core skills | See «Metadata» in [freshness-policy.md](../evolution/freshness-policy.md), which makes it optional on project skills |
| `reviewed` | core skills | `YYYY-MM-DD` |
| `scope` | no | `kit-repo`: the skill is active only in the kit's own repository, so installed projects neither render nor catalog it. Set it when «Do Not Use When» rules out every installed project. `opt-in`, for core skills only: the skill is active only in a project whose profile names it in `[skills].enabled`; `"*"` and `"@<category>"` leave it out. Set it when a project must choose the skill first, for example because it sends content to an outside service, or because it needs a program most projects do not use, such as Blender |
| `targets` | no | The tool targets the skill is rendered for, of those that have a skill folder: `claude`, `codex`, `copilot`, `antigravity`. Without it, the skill is rendered for each of them that the project uses. Set it when the steps need something only these tools have. Another tool that reads the same folder still sees the skill, so «Do Not Use When» rules that case out too |

Only `name` and `description` are rendered into tool folders; the other fields are kit metadata.

A «Do Not Use When» bullet whose only arrow leads to an `opt-in` skill, or one with `targets`, is left out of each skill folder that does not hold that skill.

## Body Shape

```markdown
# <Title>

## Use When
- <triggers>

## Do Not Use When
- <situation> → `<other skill>` or <page link>

## Inputs
- <what the runner must know or have before step 1>

## Steps
1. <imperative step; link policy instead of restating it>

## Output
- <what exists or is reported when the skill finishes>
```

- End each step on a condition the runner can check (for example "every call site in the inventory migrated"), not on an activity ("review the code"); a vague end invites stopping early.
- Keep skills within the budget in [context-budget.md](../operating-model/context-budget.md).
- Supporting files (checklists, scripts, templates used only by this skill) live in the skill folder and are linked relatively.
- A step that needs a project command names the profile key (for example `commands.test`), not a literal command.
- Project-local skills must not reuse a core skill name. To change a core skill, propose it upstream; to replace it locally, disable it in the profile and add a differently named local skill.

## Placement

- Core: `core/skills/<name>/SKILL.md`.
- Project: `.ai/project/skills/<name>/SKILL.md`.
