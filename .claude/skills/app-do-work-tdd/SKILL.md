---
name: do-work-tdd
description: Execute a unit of work end-to-end: plan, implement with tdd, validate with typecheck and tests, then commit. Use when user wants to do work, build a feature, fix a bug, or implement a phase from a plan.
argument-hint: '[issue-file] — path to an issue markdown file.'
---

# Do Work (TDD)

Execute a complete unit of work: confirm a clean slate, plan it, build it, validate it back to a clean slate, commit it.

## Clean-slate gate

A reusable check that the repo is green. Both the pre-flight and post-flight steps below
dispatch the **same** sub-agent against this definition — it only defines _what to run_ and
_what counts as clean_. Each call site owns what to do with a red result.

Dispatch a single general-purpose sub-agent (keep the noise out of the main context) to run,
from the repo root:

```bash
just check      # lint / format / typecheck across all packages
just test web   # frontend unit tests
just test api   # backend unit + integration tests (whole solution)
```

This is the milestone-internal gate: **no e2e**. (Bare `just test` would also run `e2e` — do
not use it here. The full suite incl. Playwright is the milestone-boundary `do-check` skill's job.)
`just test api` runs the whole .NET solution, so it covers both unit and integration tests.

"Clean" means every command exits 0 with no warnings. The sub-agent reports back with one of:

- `clean` — all three green, nothing to do.
- `auto-fixed-and-committed` — only at pre-flight (see step 2); trivial breakage was fixed and committed.
- `blocked: <findings>` — a red result the sub-agent did not fix, with file/location and why.

## Workflow

### 0. Set up the feature branch

Create the feature branch from the **remote milestone tip**, not from local main. Local
main and local milestone branches are typically stale (SSH fetch fails in the sandbox), so
use the remote-tracking ref directly:

```bash
git worktree add $TMPDIR/feat-issue-N remotes/origin/milestone/<milestone-name>
```

Work from that worktree (or update the local branch ref via `git update-ref` after
cherry-picking). Do **not** branch from local main — the PR will have noisy conflicts
caused by a stale merge-base.

**Sandbox note:** `git checkout -b ... remotes/origin/milestone/...` fails in the main
worktree because `.claude/skills/` is write-protected and the remote milestone adds files
there. The `$TMPDIR/` worktree path is writable, so use `git worktree add` instead.

### 1. Understand the task

If an issue file was passed as an argument, read it first — it is the source of truth for scope, acceptance criteria, and any references. Otherwise, abort the skill and ask the user to provide an issue file.

Then explore the codebase to understand the relevant files, patterns, and conventions. Delegate codebase exploration beyond ~3 greps to the built-in `Explore` agent to keep context light.

If the task is ambiguous, ask the user to clarify scope before proceeding.

### 2. Establish a clean slate (pre-flight)

Before writing any code, dispatch the **clean-slate gate** sub-agent. A red result here is
_pre-existing_ cruft — it is not yours, and it must not be allowed to contaminate this issue's
diff. The sub-agent triages each failure:

- **Trivial** (auto-fixable formatting, an unused import, a stale snapshot — mechanical, no design judgment): fix it, re-run the gate to confirm green, and commit it on its own as a standalone `chore:` commit (e.g. `chore: restore clean slate`) **before** any feature work. This keeps the cleanup's provenance separate from the issue's diff. Report `auto-fixed-and-committed`.
- **Significant** (a real logic bug, a failing test, type errors that need a design decision): do **not** fix it, and do **not** start implementing. Report `blocked: <findings>` up. The main session then surfaces the findings to the user and **waits** — the clean-slate guarantee is the point, so a non-trivial dirty slate is a hard stop, not a "noted, proceeding."

Only continue to step 3 once the gate reports `clean` or `auto-fixed-and-committed`.

### 3. Implement

Work through the plan step by step.

**Backend code** (`packages/api/**`): invoke `Skill('tdd')` and follow its red/green/refactor loop, one vertical slice at a time. Use `Skill('write-tests')` for the house conventions on how each C#/xUnit test is named and structured.

**Frontend code** (`packages/web/**`): implement directly without TDD.

### 4. Code review

Run `Skill('code-review')` to simplify the code.

### 5. Verify the slate is still clean (post-flight)

Dispatch the **clean-slate gate** sub-agent again. The semantics here are the _opposite_ of
pre-flight: a red result is caused by **this work**, so there is no triage-and-report branch.

- It must go **green as part of the feature work** — fixes ride in the feature diff, not a separate `chore:` commit.
- "Can't get it green" means **the work is not done**, not "report and continue." Loop back to step 3 (or step 4) and fix it. Repeat the gate until it reports `clean`.

### 6. Commit

Once the post-flight gate reports `clean`, run `Skill('git-commit')` to commit the work.

Branch setup, pushing, and PR creation are the caller's responsibility — this skill assumes the working branch is already checked out and only produces commits on it.

### 7. Reporting

**QA checklist** — concrete, user-facing items the user should manually verify. One bullet per behavior, phrased as an action the user takes:

- ✅ "Log in as admin → open Users page → click Add → submit form → new user appears in list"
- ❌ "Verify UserService works"

**Worktree path** — print the `cd` command the user needs to enter the worktree and run the dev server or inspect files manually:

```
cd <absolute-path-to-worktree>
```

**Lessons for CLAUDE.md** — surprises, gotchas, or conventions discovered during the work that future runs should know. Keep each point tight and rule-shaped:

- A missing convention you had to infer (e.g. "API error responses use `{ code, message }`, not RFC 7807")
- A pattern that wasted time and shouldn't next time
- A non-obvious constraint in the codebase
- Adjustments or simplifications performed with `/code-review`
  Make each item brief and precise. Focus on guidance a future agent should apply to prevent repeated errors or wasted time.

  For each point write a suggestion of where you'd recommend to put it, rules or skills
