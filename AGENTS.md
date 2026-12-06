# AGENTS.md

Rules for anyone (human or AI) writing code in this repository.

## Code principles (from the repo owner, mandatory)

1. **Simple and readable.** If something can be done in 3–5 lines, do it in 3–5 lines.
   No clever abstractions, no speculative generality, no frameworks for one use.
2. **Single responsibility.** Each function does one thing. If you need "and" to
   describe a function, split it. Keep methods short (aim for under ~25 lines).
3. **No circular dependencies.** Dependencies point one way:
   `Views → ViewModels → Services → Models`. Lower layers never reference higher ones.
   Tools never reference each other.

## Repository layout

- Each tool lives in its own top-level folder and is fully independent.
  Do not reference code in another tool's folder; copy small helpers instead.
- Inside a tool: `src/<Tool>` (WPF views only), `src/<Tool>.Core` (view models, services,
  models; no WPF so it builds and tests on any OS), `tests/`, `docs/` (spec and decisions).
- Each tool has its own workflow in `.github/workflows/`, filtered by path.

## Conventions

- Code, identifiers and comments in English. UI text in Traditional Chinese,
  kept in one place per tool (`src/<Tool>.Core/Strings.cs`).
- App targets `net11.0-windows` (WPF); Core and tests target `net11.0`.
  Nullable enabled, warnings as errors.
- Only Microsoft / .NET official NuGet packages. Ask the owner before adding any other.
- This repo is public: never commit customer names, site IPs, screenshots,
  captures (`*.pcapng`) or scan results. Test data uses `192.168.0.x` / `example`.
- Build locally with `EnableWindowsTargeting=true`; Windows behavior is verified in CI.
