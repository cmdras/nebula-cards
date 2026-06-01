# Nebula Cards — User Stories (North Star)

These stories are the source of truth for *what the system is for*. They exist to do
two jobs — and the two must not be confused:

1. **Validate designs.** Take any proposed API, schema, or screen and trace each
   story through it. If a story can't be expressed, the design has a gap. (This is
   how we caught that there was no "what's due" endpoint.)
2. **Reveal volatility.** Mine the stories for what *varies* — over time and across
   users — to decide where the internal boundaries go. **Do not** turn each story
   into a service; that's functional decomposition in disguise. Design against
   *volatility*, then validate against *these stories*.

## The one rule: the `so that` is load-bearing

Form: `As a <role>, I want <action>, so that <goal>.`

- The **goal** (`so that`) is *stable* — it's the real requirement and the acceptance test.
- The **action** (`I want`) is *how we currently serve the goal* — and it's *volatile*.

If an implementation contradicts a story's `so that`, the design is wrong — full stop.

---

## Auth

1. **As a new user**, I want to sign in with my Microsoft account, **so that** I can
   reach my decks without managing another password.

2. **As a returning user**, I want to stay signed in after the app has been idle for a
   while, **so that** I'm not re-authenticating constantly.
   > Reveals a hard **durable-session requirement** — server-side session state must
   > survive backend restarts (Render free tier spins down after ~15 min). Not a
   > nice-to-have; an explicit acceptance test.

## Decks

3. **As a student**, I want to create a deck by pasting a JSON blob, **so that** I can
   load material I prepared elsewhere quickly.
   > The stable goal is "get my external material in" — *paste* is just today's
   > mechanism. Reveals an **ingestion seam**: the *source* of cards is volatile
   > (paste → upload → shared deck → AI-generated) while a `Card` stays stable.

4. **As a student**, I want to see all my decks, **so that** I can choose what to study.

5. **As a student**, I want to delete a deck I no longer need, **so that** my list
   reflects what I actually care about. *(deletion cascades to its cards + stats)*

## The core study loop

6. **As a student**, I want to study the cards that are **due now** in a deck, **so that**
   I focus only on what I'm about to forget.
   > Reveals the **due-queue use case**. "Due" is a server-owned business rule
   > (depends on the scheduler + authoritative clock + user identity) — it must not
   > be computed on the client. The API must expose this as a use case, not force the
   > client to assemble it from a full card list.

7. **As a student**, I want to see a card's front, try to recall, reveal the back, and
   **grade** my recall, **so that** the system schedules the next review well.
   > Grading is a **scale**, not a boolean (SM-2 uses 0–5) — so right/wrong counts
   > can't even represent the input. The `so that` names the **scheduler boundary**
   > out loud: an algorithm turns (history, grade) into the next review.

## Progress

8. **As a student returning to a deck later**, I want my place in the schedule
   preserved, **so that** reviews continue correctly across sessions.
   > A review *attempt* is an immutable fact; the *schedule* is a derivation from
   > those facts. Store the facts, derive the views — so a future algorithm can be
   > adopted retroactively.

---

## Volatility map mined from these stories

| Axis of volatility | Source stories | Boundary it implies |
|---|---|---|
| **Scheduling algorithm** (SM-2 → FSRS) | 6, 7, 8 | `IReviewScheduler` engine owns its own state; orchestration contains no algorithm math |
| **Card source / ingestion** | 3 | A thin ingestion/translation boundary; domain `Card` stays stable as the source varies |
| **Auth provider** | 1 | *Low volatility for now* — BFF already shields the frontend; don't over-abstract |
| **Across-user behavior** | 6, 7 | Different users may want different schedulers — volatility *across customers*, not just over time |

> Note on what's **not** here: no story asks for "get all the cards in a deck." Any
> such endpoint exists only as a mirror of the tables, not to serve a user — treat its
> presence as a smell, not a requirement.
