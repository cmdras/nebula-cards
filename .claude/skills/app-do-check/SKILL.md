---
name: do-check
description: Check all unstaged work: Run code review, every test, run check, formatter, linter, prettier. Ensure the work builds and is PR-ready.
---

### Validate

Run the feedback loops and fix any issues. Repeat until all pass cleanly.

```bash
bun run check     # Run linter/type check on all packages
bun run test:web  # runs frontend unit tests
bun run test:api  # runs backend unit tests
```

### Code review

Run `Skill('code-review')` to simplify the code.

Run the validation loops again and fix any issues. Repeat until all pass cleanly.

```bash
bun run check        # static analysis of Typescript code with linting, typechecking, and formatting
bun run test:web     # runs frontend unit tests
bun run test:api     # runs backend unit tests
bun run test:api:int # runs integration tests
```