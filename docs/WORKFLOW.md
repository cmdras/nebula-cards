# Nebula Cards — Development Workflow

> **Status:** the operating manual for how we build Nebula Cards. *What* we build lives in
> [STORIES.md](./STORIES.md); *why the system is shaped as it is* lives in
> [ARCHITECTURE.md](./ARCHITECTURE.md). This document is the *how* — the loop we run to turn
> a story into deployed, tested code.
>
> Keep it short. If a rule here stops matching how we actually work, change the rule.

---

## 1. The load-bearing principles

Everything below falls out of four ideas. If a decision seems arbitrary, it traces to one of these.

1. **A milestone is a user-visible, deployable increment** — not a layer. You can log in and
   click the thing a milestone adds. Internal building blocks (e.g. the scheduler engine) are
   *issues inside* a milestone, never milestones of their own.
2. **AI runs at authoring time, never at run time.** The agent explores and *leaves behind a
   deterministic artifact*; CI runs only the artifact. There is no model in the pipeline — so
   "AI is slow/costly in CI" never applies.
3. **`main` is always exactly what's live.** Work accumulates on a milestone branch and merges
   to `main` only when the milestone's gate is green. A merge to `main` *is* a production deploy.
4. **Slices are vertical tracer bullets.** Every issue cuts through all layers (schema → API →
   UI → tests) and is demoable on its own. Prefer many thin slices over few thick ones.

---

## 2. The milestones

Four milestones, in order. Each is a deployable increment validated against the stories it serves.

| # | Milestone | Serves stories | Gate (done-criterion) |
|---|---|---|---|
| **M0** | **Deploy skeleton** | — (infra) | Smoke: app loads, version/health responds, **survives a Render cold start** |
| **M1** | **Auth + durable session** | 1, 2 | Login round-trips; **the session survives a backend restart** (story 2 is an explicit acceptance test, not polish) |
| **M2** | **Decks** — ingest JSON / list / delete | 3, 4, 5 | Browser journey: paste JSON → deck appears (with `dueCount`) → delete |
| **M3** | **Study loop** | 6, 7, 8 | Browser journey: queue → reveal → grade → advance → resume; **+ the SM-2 engine unit-tested in isolation** |

Notes that keep the milestones honest:
- **M0 is infra**, so its gate is a smoke test, not a user journey. Not every milestone gets a
  browser test — each gets *the gate appropriate to it*.
- **M3 folds in the scheduler.** The pure `IReviewScheduler` / SM-2 function
  ([ARCHITECTURE §3.1](./ARCHITECTURE.md)) is the first issue inside M3, gated by unit tests —
  not a separate milestone, because it has no user-visible surface.
- **`dueCount` before the scheduler exists** is just the card count — never-studied cards are
  "due" ([ARCHITECTURE §5](./ARCHITECTURE.md)), so M2 stands alone and stays correct.

---

## 3. The per-milestone loop

We run the same loop for every milestone, using project-specific versions of four skills:

```
grill-with-docs   →   to-prd        →   to-issues          →   do-work-tdd (per issue)
(sharpen this        (one PRD,          (N tracer-bullet         (TDD api / direct web /
 milestone;           ready-for-          vertical slices →        check + tests /
 update CONTEXT       agent label)        issues on the            code-review / commit)
 + ADRs inline)                           tracker)
```

1. **`grill-with-docs`** — HITL. Stress-test *this milestone's* plan against the domain
   language and documented decisions; sharpen terms in `CONTEXT.md` and capture genuinely
   hard-to-reverse trade-offs as ADRs, inline as they crystallise.
2. **`to-prd`** — synthesize the conversation into **one PRD per milestone**, hunting for deep
   modules that can be tested in isolation. Publish it to the tracker with `ready-for-agent`.
3. **`to-issues`** — break the PRD into **tracer-bullet vertical slices**, each an
   independently-grabbable issue. This is where the milestone becomes bite-sized, reviewable
   increments. Don't re-slice work that's already vertical.
4. **`do-work-tdd`** — execute one issue end-to-end: TDD on `packages/api`, direct on
   `packages/web`, run the feedback loops (`bun run check` / `test:web` / `test:api` /
   `test:api:int`), `code-review`, commit. One issue → one branch → one PR.

Each issue PR is reviewed **into the milestone branch** (small, individual reviews — the whole
point of slicing). The milestone branch is what later merges to `main`.

---

## 4. Branch & deploy model

```
issue branch ──PR (reviewed)──▶ milestone branch ──(local gate green)──▶ main ──▶ prod deploy
                                       │                                            │
                                       │  E2E gate runs LOCALLY against a           └─▶ post-deploy
                                       │  prod-shaped build (just preview)              smoke
                                       │  BEFORE the feature→main PR
```

- **Issue branches** merge into the **milestone branch** via small, individually-reviewed PRs.
- The milestone's **E2E suite is the gate, and it runs locally** against a production-shaped
  build — the .NET BFF serving the built SPA on one origin (`just preview`) — *before* the
  milestone branch is merged. There is **no Render preview environment**; Render only ever
  runs `main`. (See [ADR-0002](./adr/0002-e2e-gates-locally-no-preview-env.md).)
- When the gate is green, the **milestone branch merges to `main`**, which **triggers the
  production deploy**. `main` is therefore always exactly what's live (principle 3).
- Immediately after the deploy, a **post-deploy smoke** (`/` loads + `/health` responds) runs
  once against the **live production URL** — the backstop for "works locally, breaks on
  Render." Render's one-click rollback covers a bad deploy.
- This decouples *merge cadence* (per issue, small) from *deploy cadence* (per milestone).

---

## 5. Testing strategy

**Playwright is the single substrate** — the same tool the agent explores with and the tool CI
replays. One set of locators, one mental model.

| Layer | When | Who runs it | Notes |
|---|---|---|---|
| **Unit** (api) | per issue | `do-work-tdd` (TDD) | Pure modules — e.g. the SM-2 engine — tested in isolation |
| **Component** (web) | per issue | `do-work-tdd` | Testing Library; built directly, not TDD |
| **E2E** (browser) | per milestone | locally + CI, headless | The **milestone gate**; runs against a prod-shaped local build (`just preview`); deterministic, no AI |

**Authoring vs. running** (principle 2):
- *Authoring time:* the agent drives a real browser through the milestone's use cases via the
  **Playwright MCP** (accessibility-tree based — cheap, fast, no vision model), against the
  **prod-shaped local build** (`just preview` — one origin, like production). It uses the
  `--caps=testing` tools (e.g. `browser_generate_locator`) to crystallise what it verified into
  `e2e/*.spec.ts`.
- *Run time:* CI replays `playwright test` headless against the same prod-shaped local build —
  deterministic, parallel, **no model, no token cost**, **no deployed environment required**.
  These specs are the merge gate; they run *before* the feature→`main` PR (§4). A separate
  one-spec **post-deploy smoke** runs against the live production URL after the deploy.

Conventions that keep this stable:
- Add **`data-testid`** to interactive components (Playwright's default `testIdAttribute`) so
  generated locators don't churn.
- Use the MCP **`secrets`** config to keep credentials out of the agent transcript.

**The auth exception (M1).** Playwright in CI can't perform the real Microsoft login (account,
MFA, consent). The CI suite starts *already authenticated* via a captured `storageState` or a
**test-only session-seeding endpoint**, and tests the post-login app — not the Microsoft hop
itself. (This is the test-only seam noted when we chose real auth with no dev-login stub.)

---

## 6. Setup prerequisites (M-pre)

The workflow above assumes scaffolding the repo doesn't have yet. Stand these up (in due time)
before the first `to-prd` run depends on them:

- [ ] **Issue tracker + triage labels** (GitHub Issues + `ready-for-agent`, …) — `to-prd` /
      `to-issues` publish here.
- [ ] **Project-specific versions of the four skills** in `.claude/skills/` — including defining
      the `bun run test:api` / `test:api:int` scripts `do-work-tdd` expects.
- [ ] **Playwright + Playwright MCP** installed and wired; `data-testid` convention adopted.
- [ ] **Render production service** (deploys from `main`) + CI that runs `playwright test`
      against a prod-shaped local build (`just preview`) — **no preview env**, see
      [ADR-0002](./adr/0002-e2e-gates-locally-no-preview-env.md). Plus a post-deploy smoke.
- [ ] **`CONTEXT.md` + `docs/adr/`** introduced to *complement* (not rewrite) `STORIES.md` /
      `ARCHITECTURE.md` — a domain glossary and decision log, not a re-statement of the architecture.
- [ ] **Auth test seam** chosen (captured `storageState` vs. test-only session-seeding endpoint).

---

## 7. Pointers

- *What* we build (north star): [STORIES.md](./STORIES.md)
- *Why* the system is shaped this way: [ARCHITECTURE.md](./ARCHITECTURE.md)
- Background (historical): [CONCEPT.md](./CONCEPT.md), [DESIGN_PITCH.md](./DESIGN_PITCH.md)
- Domain glossary & decision log: `CONTEXT.md` + `docs/adr/` *(introduced in M-pre)*
</content>
</invoke>
