---
owns: "Stack pack schema and kinds: how language, framework, and infrastructure knowledge is written, bound to paths, and kept current"
volatility: evolving
reviewed: 2026-10-09
---

# Stack Pack Spec

A stack pack holds what a capable model gets wrong or cannot know when it works in one language, framework, or infrastructure tool. Packs are composed into agents through the project binding and rendered as path-scoped rules for tools that support them.

## When

- adding or editing a stack pack,
- binding a stack to paths or owners in a project.

## Route Away When

- adding a pack step by step: the `kit-stack-add` skill,
- binding syntax in the profile: [project-overlay.md](../integration/project-overlay.md),
- how path-scoped rules are rendered per tool: [tool-adapters.md](../integration/tool-adapters.md).

## Kinds

<!-- agentkit:table stack-kinds -->
| Kind | Folder | Covers |
|---|---|---|
| `language` | `core/stacks/languages/` | A programming or query language and its ecosystem tooling |
| `framework` | `core/stacks/frameworks/` | An application, UI, game-engine, data, or ML framework |
| `infra` | `core/stacks/infra/` | Containers, orchestration, infrastructure as code, CI services, cloud platforms and managed backend services |

## Frontmatter

Write values per «Frontmatter Form» in [README.md](README.md).

| Field | Required | Rule |
|---|---|---|
| `id` | yes | Lowercase kebab-case, equal to the file name without `.md` |
| `title` | yes | Display name |
| `kind` | yes | A value from «Kinds» |
| `applies_to` | yes | Default path globs where the pack is relevant; `[]` when paths cannot identify it. The profile may override them |
| `related` | no | Ids of packs often used together |
| `volatility` | yes | Normally `volatile`; see [freshness-policy.md](../evolution/freshness-policy.md) |
| `reviewed` | yes | `YYYY-MM-DD` |
| `sources` | yes | Official documentation and release-note URLs used to verify the pack |

## Body Shape

```markdown
# <Title>

## Detect
- <how to learn the project's actual setup: config files, versions, package manager, scripts>

## Conventions
- <choices between valid options, and rules that agents break without them>

## Verify
- <checks that are easy to miss, and commands that need the user's confirmation>

## Pitfalls
- <surprising behavior of the tool, each with the correct alternative>

## Version Notes
- <version-sensitive fact> (as of <YYYY-MM>, per <source>)
```

## Rules

- Write a line only when it changes what a capable model does: a fact that depends on a version, surprising behavior of the tool, a choice between valid options, or a confirmation before a command touches a real resource. Leave out common idioms, beginner mistakes, standard commands, and files every project of the stack has. When unsure, give a subagent a small task without the line and read the result; keep the line when the result breaks it. A dispatched owner asks the main session to run that trial.
- Leave out a section that has no such line.
- The project's real configuration outranks the pack's defaults; `Detect` comes first where the pack has one.
- Put anything that changes between releases in `Version Notes` with a date and source, so freshness review can find it.
- Do not restate surface boundaries or general engineering rules; agent cards and wiki pages own those.
- Packs may be auto-loaded whenever a matching file is touched, so keep them within the budget in [context-budget.md](../operating-model/context-budget.md) and keep `applies_to` narrow.
