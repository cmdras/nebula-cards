# Single-origin BFF: the .NET backend serves the React SPA

The .NET BFF serves both the built React SPA (static assets) and the `/api` endpoints
from **one Render service on one origin**, rather than splitting the SPA onto Render's
free static-CDN tier and running the API separately.

**Why:** the session story (ARCHITECTURE §6.2) depends on an `httpOnly; Secure;
SameSite=Strict` cookie, which is only clean when the SPA and API share an origin ("the
BFF *is* the API"). Splitting them forces `SameSite=None`, CORS, and a separate
auth-callback origin — re-litigating a settled auth decision for a CDN we don't need at
this scale.

**Cost:** still free. We use Render's free **Web Service** tier instead of the free
**Static Site** tier — both are $0. The free Web Service spins down after ~15 min idle
(~30s cold start), which is precisely the behavior ARCHITECTURE §6.1 is built around (no
in-memory per-user state). A paid always-on instance ($7/mo) is the escape hatch if the
cold start ever bothers real users.

**Consequences:** we forgo Render's free static-CDN tier; the .NET process serves static
files itself (slightly slower, no edge cache — negligible for an exam-prep app). Locally,
dev still runs two processes (Vite :3000 + API :5204) with Vite's `/api` proxy preserving
the single-origin behavior. Revisit only if global static-asset latency becomes a real
problem.
