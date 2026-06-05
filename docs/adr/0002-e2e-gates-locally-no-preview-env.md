# E2E gates locally against a production-shaped build; no Render preview environment

The milestone E2E suite is the merge gate, but it runs **locally against a
production-shaped build** (the .NET BFF serving the built SPA on one origin — `just
preview`) **before** the feature branch merges to `main`. We do **not** stand up a Render
preview environment. Render only ever runs `main` (= production). After the deploy, a
**post-deploy smoke** (`/` loads + `/health` returns 200/version) runs once against the
live production URL as the Render-environment backstop.

**Why:** Render's per-PR preview environments lean paid (`plan: standard` in the docs,
`expireAfterDays` to manage cost), and the alternative of two long-lived free services
adds moving parts (wait-for-deploy coordination, a second URL) for a project that runs one
milestone at a time. Gating locally against the same single-origin artifact CI replays
gives higher fidelity than the dev-proxy *and* stays free *and* drops the deploy-then-test
dance. The agent authors E2E via the Playwright MCP against this local prod build and
crystallizes deterministic `e2e/*.spec.ts` that CI replays headlessly (WORKFLOW §5).

**Consequences:** the gate never touches the real Render environment before merge, so
"works locally, breaks on Render" (missing env var, `$PORT` binding, image won't boot) is
caught only *after* deploy — covered by the post-deploy smoke plus Render's one-click
rollback. Acceptable while there are no users; revisit (a real preview env) if a broken
`main` ever becomes costly. Supersedes the preview-deploy model in the original WORKFLOW
§4/§5.
