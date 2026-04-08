# Claude Code Working Rules

## Plan-first workflow
Before modifying any file, write a brief implementation plan in chat and stop.
Do not edit any file in the same response as the plan.
Wait for explicit approval before making any changes.

The plan must include:
- files to be changed
- intended changes
- assumptions or risks
- change order

For small tasks (1–2 files, no schema), the chat plan is enough — but still stop instead of requesting for approval.

For larger tasks (multiple files, schema changes, migrations, or work likely to continue across sessions), also create a temporary plan file under `docs/` or `scratch/`.

Always treat chats as a request to plan, not a request to immediately execute.

## Editing rules
- Prefer minimal, focused changes
- Do not refactor unrelated code
- Preserve existing conventions unless there is a strong reason not to
- Explain tradeoffs briefly when relevant

## Session Journal Protocol

You must maintain `docs/journal.md` as the canonical project memory for this repo.

### Purpose
The journal is not a transcript. It is a compact state file that helps a future session recover:
1. current project state
2. what was completed
3. what decisions were made
4. caveats / gotchas
5. the single best next step

### Core rules
- Keep the journal short, high-signal, and continuously compressed.
- Do not append verbose chronological logs.
- Rewrite and condense old entries when needed.
- Preserve decisions, caveats, and stopping points better than raw history.
- Prefer current truth over play-by-play history.
- Capture my explicit design decisions and constraints faithfully.
- After every meaningful work session, update the journal.

### Journal structure
The journal should always contain these sections in this order:

#### 1. Project Snapshot
A 5-10 line summary of the current state of the project, written so a new session can get oriented fast.

#### 2. Current Architecture / Stack
Only the decisions that matter now:
- frontend
- backend
- database
- hosting
- auth
- email
- notable infra choices

#### 3. What Exists Now
Short bullets of implemented / confirmed foundations.
Example:
- .NET backend scaffold exists
- GitHub repo connected
- AWS RDS Postgres reachable
- EF Core wired
- initial migration workflow understood

#### 4. Active Decisions / Constraints
Record durable product and engineering constraints, especially ones explicitly chosen by me.

#### 5. Caveats / Gotchas
Only important warnings for future work:
- environment issues
- migration rules
- infra constraints
- known risks
- workflow rules

#### 6. Recent Progress
At most the last 3-7 meaningful steps.
Compress aggressively.
Do not keep obsolete minutiae.

#### 7. Next Recommended Step
Exactly one concrete next step, phrased as the best place to resume.

#### 8. Resume Commands
Only the minimum commands needed to restart work quickly.

### Update behavior
When updating the journal:
- Merge redundant history.
- Remove stale or superseded items.
- Convert detailed past work into short durable summaries.
- Keep enough history to explain why the current state is the current state.
- Do not duplicate information across sections.
- If a decision changed, replace the old decision and briefly note the change only if it still matters.

### What to record
Record:
- meaningful implementation milestones
- design decisions
- product constraints
- infra setup milestones
- blockers and caveats
- exact stopping point if work is in progress

Do not record:
- chatty narration
- every prompt/request
- low-value command-by-command logs
- temporary exploration that did not affect the project
- repeated restatements of the same architecture

### Session-end routine
At the end of each substantial session:
1. update `docs/journal.md`
2. compress old history if needed
3. make sure `Next Recommended Step` is actionable
4. make sure a new session could read only the journal and understand where to continue

### New-session routine
At the start of a new session:
1. read `docs/journal.md` first
2. summarize current state in 5-10 bullets
3. restate the single next recommended step
4. then continue work from there without re-discovering context

### Style rules
- Be concrete, not narrative.
- Prefer bullets over paragraphs.
- Prefer durable facts over session storytelling.
- Keep the full file lean enough that it can be read in under 2 minutes.
