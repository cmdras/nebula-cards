# Nebula Cards — Architecture

> **Status:** SKELETON — sections marked 🔲 are unresolved decisions we fill in together.
> This document captures *why the system is shaped the way it is* and *where the
> boundaries are*. It is a map, not the territory — keep it under ~3 pages and link
> out for detail. North star for *what* we're building: [STORIES.md](./STORIES.md).
>
> **Legend:** ✅ decided & stable · 🔲 decision needed · 🔗 lives elsewhere (don't restate)

---

## 1. What this system is

✅ A mobile-first flashcard web app for studying and exam prep. Multi-user; each user
owns decks of cards and has independent study progress driven by a spaced-repetition
scheduler.

Why it exists and who it's for: see [STORIES.md](./STORIES.md). This document does not
restate the requirements — it explains the *structure* that serves them.

---

## 2. The shape (components & boundaries)

✅ Stack: React (mobile-first) · .NET/C# backend · PostgreSQL (Neon) · Microsoft OAuth via BFF · Render hosting.

```
[ React SPA ]
     │  httpOnly session cookie only — never a token
     ▼
[ BFF / .NET backend ]
     │   ├─ Orchestration (use-case handlers)
     │   ├─ Scheduler boundary  ◀── the key volatility (see §3)
     │   └─ Data access
     ▼
[ PostgreSQL ]
```

✅ Internal layers (confirmed once §3 settled):
- **Orchestration** — use-case handlers (one per story-level action). Records facts, calls
  the scheduler, persists results. Contains *no* algorithm math.
- **Scheduler engine** — `IReviewScheduler`, the encapsulated volatility (§3.1).
- **Data access** — reads/writes `ReviewLog` and `CardSchedule` (§4).

---

## 3. Volatilities & the boundaries that encapsulate them

*The heart of this document. For each: what varies, and what boundary contains the blast radius.*

### 3.1 Scheduling algorithm (highest volatility)
✅ **DECIDED.** SM-2 today → FSRS / others later. Each algorithm owns a *different state
shape*, so the system never knows which one is running.

**Contract** — a pure function; given current state + how the recall went + now, return
the next state:

```csharp
ReviewState Grade(ReviewState current, Grade grade, DateTime now);
```

- **`ReviewState` is opaque** to everything outside the scheduler — only the algorithm
  understands its fields. It is persisted as an opaque blob (§4) and never inspected by
  orchestration, the API, or the UI.
- **`Grade` is a 4-button UI scale** — `Again / Hard / Good / Easy` — *not* the
  algorithm's internal scale. The scheduler translates the 4 buttons to whatever it needs
  (SM-2's 0–5, FSRS's ratings) internally. **Why:** decouples the UI from the algorithm,
  so swapping the scheduler never changes the study screen. (A small volatility boundary
  of its own.)
- **"What's due now" is server-owned**, computed against the server clock and the
  authenticated user — never the client (see §5, story #6). It reads the extracted
  `next_review_at` projection (§3.2), not the opaque blob.

### 3.2 Storage: facts vs. derivations
✅ **DECIDED.** The source of truth is an **immutable review log**; the schedule is a
**materialized derivation** of it.

- **`ReviewLog`** — append-only facts (`userId, cardId, grade, reviewedAt`). Never
  updated. This is the truth.
- **`CardSchedule`** — derived, rebuildable by replaying the log through the scheduler.
  Holds the **opaque `state` blob** (boundary stays clean) *plus* one **extracted,
  indexed `next_review_at`** column (queries stay fast). Pattern: *extract the minimum
  projection you must query; keep the rest opaque.*
- **Single writer:** only the scheduler writes `state` and `next_review_at`, in the same
  transaction — so the denormalized `next_review_at` can't drift from the blob.
- **Why the log matters:** it lets us adopt a new algorithm *retroactively* — change the
  blob shape, replay each user's `ReviewLog`, rebuild `CardSchedule`. Aggregate counts
  (the original pitch's `TimesRight/TimesWrong`) threw this data away and couldn't.

### 3.3 Card ingestion
🔲 **DECIDE:** the ingestion/translation seam.
- What varies: the *source* of cards (paste JSON → upload → shared deck → AI-generated).
  A domain `Card` stays stable.
- Open questions: where does untrusted external JSON get validated and translated into
  domain cards, so the messy input format never reaches the domain model?

### 3.4 Auth provider — *deliberately NOT abstracted*
✅ Microsoft OAuth only, for now. The BFF already shields the frontend from token
mechanics (real volatility encapsulated). We do **not** build a provider-agnostic auth
layer — that volatility isn't real yet. (Revisit if a second provider is requested.)

---

## 4. Data model

✅ **DECIDED** (driven by §3.1 + §3.2). Stable entities hold no algorithm-specific
fields; everything the scheduler needs lives in the opaque `state` blob.

```
User      ( id, ... )                                   -- identity anchor
Deck      ( id, userId, name, domain )                  -- owned by a user
Card      ( id, deckId, front, back, tags, difficulty ) -- belongs to a deck

ReviewLog ( id, userId, cardId, grade, reviewedAt )     -- immutable facts (the truth)

CardSchedule ( userId, cardId,                          -- PK (userId, cardId)
               next_review_at  timestamptz,             -- extracted projection; INDEXED
               state           jsonb )                  -- opaque; owned by IReviewScheduler
                                                         -- derived from ReviewLog; rebuildable
```

Notes:
- `Card.domain` stays; `Card.tags` is a JSON array. `difficulty` is an authoring hint on
  the card — distinct from the scheduler's per-user state.
- **No `UserCardStats` with `TimesRight/TimesWrong`** — that was an SM-2-shaped leak that
  couldn't even hold real SM-2 state. Replaced by `ReviewLog` + `CardSchedule`.
- 🔲 **`StudySessions`** — does it earn its place? Deferred until a story needs
  session-level data (summaries/analytics). Story #7's "schedule the next review" is
  served by `ReviewLog` alone. Left out until proven necessary.

🔗 Column-level detail beyond the boundaries lives with the schema/migrations, not here.

---

## 5. API surface

✅ **DECIDED** by tracing every story in [STORIES.md](./STORIES.md) through the design.
Endpoints are shaped by **use cases**, not tables.

```
Auth
  GET    /api/auth/login        → 302 redirect to Microsoft (NOT a POST)   [story 1]
  GET    /api/auth/callback     → completes OAuth, sets httpOnly cookie    [story 1]
  GET    /api/auth/me           → current user, or 401                     [stories 1,2]
  POST   /api/auth/logout       → clears the session                       [hygiene]

Decks
  GET    /api/decks             → user's decks, each with a dueCount        [story 4]
  POST   /api/decks             → create from pasted JSON (ingestion seam)  [story 3]
  DELETE /api/decks/{deckId}    → cascade: cards + schedules (+ logs? 🔲)   [story 5]

Study loop
  GET    /api/decks/{deckId}/queue   → cards due now for this user          [story 6]
  POST   /api/cards/{cardId}/grade   → append ReviewLog, run scheduler,     [story 7]
                                       upsert CardSchedule. body: {grade}
```

**Stories that need no endpoint** (they *validate* the design rather than extend it):
- Story 2 (stay signed in) → durable session (§6) + `/api/auth/me`.
- Story 8 (resume later) → `CardSchedule` persists and the queue is date-driven, so
  "continue where I left off" is free. No study state held in memory.

**Removed / changed from the original pitch — each justified by a story (or its absence):**
- `POST /api/auth/login` → `GET /api/auth/login` — OAuth start is a browser redirect.
- `GET /api/decks/{deckId}/cards` (all cards) — **removed.** No story asks for it; it
  existed only as a table mirror. (A card editor would be a separate, unwritten story.)
- `GET /api/decks/{deckId}` (single deck) — **deferred.** Not story-backed; study goes
  straight to the queue. Add when a screen needs it.
- `POST .../cards/{cardId}/attempt` → `POST /api/cards/{cardId}/grade` — `cardId` is
  globally unique, so the route need not nest under a deck; body carries the 4-button grade.

**Design subtleties the trace surfaced:**
- The **queue must include never-studied cards** — new cards have no `CardSchedule` row,
  so the query is a left-join (`schedule IS NULL OR next_review_at <= now()`), not a plain
  filter. New cards are "due."
- **Reveal-the-back needs no endpoint** — the card's `back` already ships in the queue
  payload; revealing is client-side.

🔲 **Open:** deck-deletion cascade — do we delete the immutable `ReviewLog` (§3.2 treats it
as truth) or keep it for analytics after the deck is gone? Defaulting to cascade-delete
until a story needs retained history.

🔗 Per-endpoint request/response schemas → OpenAPI / API docs, not here.

---

## 6. Cross-cutting constraints

### 6.1 Deployment shapes the design → the backend is stateless between requests
✅ **DECIDED.** Render free tier spins down after ~15 min idle (~30s cold start); Neon
persists. **Anything held in process memory dies on every spin-down** — which would log
every user out constantly and break story #2. Rule: **the backend keeps no per-user state
in memory; all durable state lives in Postgres (Neon).**

This is subtler than "store the session somewhere" — there are *two* pieces of in-memory
state that bite, and the cold-start problem doesn't vanish by switching to cookies, it
just *moves*:

- **Identity / auth cookie.** We use ASP.NET Core's encrypted auth cookie (the identity
  travels in the cookie, `httpOnly` so JS can't read it). The catch: the cookie is
  encrypted with the **Data Protection key ring**, which is *in-memory by default and
  regenerates on restart* — so a cold start would invalidate every cookie = mass logout.
  Fix: **persist the key ring to Postgres.** (Choosing the self-contained cookie didn't
  remove the durable-storage need; it relocated it from "session rows" to "the key ring.")
- **OAuth token cache.** MSAL's token cache is **in-memory by default and lost on
  restart** (confirmed in `Microsoft.Identity.Web` docs). If/when we call downstream APIs
  on the user's behalf, use a **distributed token cache backed by Postgres** — never the
  in-memory cache.

> **Trade-off on record:** we chose the framework-native encrypted cookie over a
> hand-rolled server-side session table. The session-table alternative buys *instant
> global revocation* (delete the row → logged out everywhere) at the cost of a DB read per
> request and more code. Not worth it yet for an exam-prep app; revisit if we need
> forced logout / session management. (🔲 open until a story demands revocation.)

### 6.2 Auth flow (BFF, confidential client)
✅ **DECIDED.** The BFF runs the **authorization-code flow with PKCE as a confidential
client**, entirely server-side, via `Microsoft.Identity.Web`. Multi-tenant (personal
`@outlook.com` + work/school accounts). The browser only ever holds the `httpOnly`,
`Secure`, `SameSite` session cookie — never a token. `SameSite=Strict` is viable because
the SPA and API are the **same origin** (the BFF *is* the API).

Lifecycle:
```
1. SPA calls a protected endpoint / has no session  →  redirect to login
2. GET  /api/auth/login      → 302 to Microsoft (a browser redirect, NOT a POST)
3. user authenticates at Microsoft
4. Microsoft → GET /api/auth/callback?code=...
5. BFF exchanges code (+ PKCE verifier + client secret) for tokens — server-side
6. BFF stores tokens (distributed cache, §6.1) and sets the httpOnly session cookie
7. cookie rides every SPA→API request automatically
   - GET  /api/auth/me      → current identity, or 401
   - POST /api/auth/logout  → clear cookie + session state
```

**Why PKCE here is belt-and-suspenders, not load-bearing:** as a confidential client the
client secret is the primary protection; PKCE is added per OAuth 2.1 / Security BCP and is
enabled by the framework by default — we don't implement it. (A SPA doing its *own* OAuth
would be a public client where PKCE *is* load-bearing — the BFF is what lets us avoid that
posture, keeping tokens out of the browser entirely.)

---

## 7. Out of scope / known debt

✅ **DECIDED — deliberately not built yet.** Each item below is an *intentional* omission,
not an oversight. The point of listing them: a newcomer can tell a deliberate gap from a
bug, and each has a **trigger** that says when it earns its way in. Most ride a boundary we
already built, so adding them later is local, not structural.

| Not built yet | Why deferred | Trigger to build it |
|---|---|---|
| **Card / deck editing** (update endpoints, editor UI) | Today: create-by-JSON-paste + delete only. Editing is a separate, unwritten story. | A story for in-place editing. (Would also revive a scoped "list cards" read — see below.) |
| **`GET /decks/{deckId}/cards`** (list all cards) | Removed as a table-mirror; no current story needs it (§5). | The card-editor story above — scoped to an editing screen, not the study loop. |
| **`GET /decks/{deckId}`** (single deck detail) | Not story-backed; study goes straight to the queue (§5). | A screen that needs deck metadata on its own. |
| **Deck sharing / import** (Anki, Quizlet) and **AI-generated decks** | The ingestion seam (§3.3) is *positioned* for varied sources but only JSON paste is wired. | A story for shared/imported/generated decks — slots behind the existing seam. |
| **FSRS (or other) scheduler** | Only SM-2 implemented; `IReviewScheduler` (§3.1) + the immutable `ReviewLog` (§3.2) are ready, including retroactive replay. | A decision to improve scheduling quality. |
| **Per-user choice of scheduler** (volatility *across users*) | The boundary supports it; not exposed. | A power-user story wanting a specific algorithm. |
| **`StudySessions`** (session-level data) | Story #7 is served by `ReviewLog` alone; no story needs session summaries/analytics (§4). | A story needing per-session stats or summaries. |
| **Forced logout / session revocation** | The encrypted-cookie choice (§6.1) trades away instant global revocation. | A security/session-management story → switch to a server-side session table. |
| **`ReviewLog` retention after deck delete** | Deck deletion currently cascade-deletes logs (§5). | A story needing retained history/analytics after deletion. |
| **Auth-provider abstraction** (Google, email/password) | Microsoft-only; that volatility isn't real yet (§3.4). The BFF already shields the frontend. | A second provider is actually requested. |

---

## 8. Pointers

- North star (requirements): [STORIES.md](./STORIES.md)
- Background (historical): [CONCEPT.md](./CONCEPT.md), [DESIGN_PITCH.md](./DESIGN_PITCH.md)
  *(ARCH_PITCH.md was superseded by this document and removed.)*
- Decision log: *(future — `docs/adr/` when rationale outgrows §3–§4)*
