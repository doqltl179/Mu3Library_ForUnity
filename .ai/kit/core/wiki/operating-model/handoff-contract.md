---
owns: "The packet passed between owners and the shape and language of the final report to the user"
volatility: evolving
reviewed: 2026-10-09
---

# Handoff Contract

## When

- work moves between owners, or is dispatched to a subagent,
- an owner returns results,
- the final report goes to the user.

## Route Away When

- whether information should be persisted beyond the session: [memory-policy.md](memory-policy.md).

## Packet

Use for every non-trivial dispatch or return. A one-line handoff is enough for trivial work.

```markdown
## Handoff
- Unit: <one bounded unit, not the whole request>
- From → To: <owner> → <owner>
- Objective: <outcome and acceptance criteria>
- Status: not-started | in-progress | blocked | review-needed | complete
- Write scope: <paths this owner may change>
- Read set: Received: <excerpt output> · May open: <stamp or commit IDs, and the part to read> · Already loaded: <files>
- Done: <facts only, no transcripts>
- Artifacts: <files, commits, commands, outputs the next owner needs>
- Verification: <commands run and results; what was not run>
- Constraints: <contracts, boundaries, budgets that must hold>
- Open questions / Risks: <items that affect the next decision>
- Requested gate: <reviewer(s) or none>
- Persist: none | lesson | project wiki | upstream — <reason>
```

## Read Set

The receiver works from what the packet gives it instead of reading again what the sender already read. `Read set` carries the unit's read set («Scope Analysis» in [concurrency.md](concurrency.md)) in three groups:

- **Received:** each part the unit must follow (a rule section, a spec section, code it calls or imitates), as the output of `agentkit.py excerpt`, which prints each part with its stamp. Run it when dispatching, on the checkout the receiver works in, or on the branch that checkout will be cut from. Never quote from memory: what you read is stale once you edited the file or ran `sync`, a merge, a pull, or a branch switch.
- **May open:** a file the unit edits, since most tools must read a file before editing it, a part over the excerpt limit, or a long page the receiver may need only in part, as its stamp (`agentkit.py stamp`) and the part to read; a diff, as its commit IDs.
- **Already loaded:** files the receiver's tool loads by itself, such as `AGENTS.md` and, for a rendered agent, its own card; never tell it to read them. List `AGENTS.md` here only when the receiver's checkout has the same `AGENTS.md` stamp as yours; otherwise it goes under May open.

A return packet's `Read set` lists the stamps of the files outside its write set that its result rests on.

## Field Rules

- Facts, not narration. Summarize command output to the result, the failure point, and affected files.
- State the objective and acceptance criteria in the packet; give the content the unit relies on per «Read Set», and point to issues, plans, and commits by number, link, or path.
- `Verification` lists only what actually ran in this task.
- A `blocked` status names what unblocks it.

## Report Shape

The final report to the user, written in `project.language`:

1. The outcome in one or two sentences.
2. What changed: files or artifacts, grouped by unit.
3. Verification: what ran and the result; what did not run and why.
4. Decisions made on the user's behalf, and anything left for the user (merges, approvals, choices).
5. Follow-ups registered (issue numbers) or deferred.

Keep it to what the user needs to act on; omit process narration.
