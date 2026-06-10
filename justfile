# nebula-cards task runner.
# Thin orchestration over the per-package scripts — `just` delegates into
# `bun run --filter`, `dotnet`, and `playwright` rather than duplicating logic.
# Run `just` with no arguments to list every recipe.

set shell := ["bash", "-uc"]

# List available recipes.
default:
    @just --list

# --- Dev -------------------------------------------------------------------

# Run the web dev server and the API together (Ctrl-C stops both),
# each line prefixed with a colored [web]/[api] tag.
dev:
    export FORCE_COLOR=1; trap 'kill 0' EXIT; \
    bun run --filter web dev 2>&1 | sed -u $'s/^/\e[36m[web]\e[0m /' & \
    dotnet run --project packages/api 2>&1 | sed -u $'s/^/\e[32m[api]\e[0m /' & \
    wait

# Web dev server only (Vite on :3000).
dev-web:
    bun run --filter web dev

# API only.
dev-api:
    dotnet run --project packages/api

# `--no-launch-profile` is required: without it, `dotnet run` reads launchSettings.json
# which forces ASPNETCORE_ENVIRONMENT=Development, defeating the prod-shape goal
# (OpenAPI would be mounted, env-gated middleware would not match production).
# Build the SPA and serve it from a single .NET process on :5204 (prod-shaped, no proxy).
preview:
    just build
    ASPNETCORE_ENVIRONMENT=Production dotnet run --project packages/api --no-launch-profile --urls http://localhost:5204

# --- Build -----------------------------------------------------------------

# Build the web bundle and copy it into the API's wwwroot for single-origin serving.
build:
    bun run --filter web build
    rm -rf packages/api/wwwroot
    cp -r packages/web/dist packages/api/wwwroot

# Restore the .NET solution.
#
# `-m:1` is mandatory under the local sandbox. A multi-node build spawns
# out-of-proc MSBuild worker nodes, and each one opens a named-pipe socket the
# sandbox denies (`SocketException (13): Permission denied`), which fails the
# whole restore with a misleading MSB4276 fallback. A single in-process node
# sidesteps the socket entirely — the same reason `test` below passes `-m:1`.
# (Sibling sandbox note: Directory.Build.props, on SourceLink.)
restore:
    dotnet restore nebula-cards.slnx -m:1

# Build the .NET solution (single-node — see `restore` for why `-m:1`).
build-api:
    dotnet build nebula-cards.slnx -m:1

# --- Test ------------------------------------------------------------------

# Run a stack's tests (web|api|unit|int|e2e); no arg runs all.
test stack="all":
    case "{{stack}}" in \
        web)  bun run --filter web test --run ;; \
        api)  dotnet test nebula-cards.slnx -m:1 ;; \
        unit) dotnet test packages/api.tests/api.tests.csproj -m:1 ;; \
        int)  dotnet test packages/api.integration.tests/api.integration.tests.csproj -m:1 ;; \
        e2e)  bun run test:e2e ;; \
        all)  just test web && just test api && just test e2e ;; \
        *)    echo "unknown stack: {{stack}} (web|api|unit|int|e2e|all)" >&2; exit 2 ;; \
    esac

# --- Quality ---------------------------------------------------------------

# Lint / format / typecheck across all packages.
check:
    bun run --filter '*' check

# Full PR gate: quality checks, then the whole test suite.
ci: check
    just test

# --- Codegen ---------------------------------------------------------------

# Regenerate the typed API client (API must be up on :5204 — see dev-api).
gen-api:
    bun run --filter web gen:api

# --- Housekeeping ----------------------------------------------------------

# Remove build artifacts across all packages.
cleanup:
    bun run --filter '*' cleanup
