# Progress

Design: [docs/specs/2026-12-07-mqdframework-design.md](docs/specs/2026-12-07-mqdframework-design.md)

- [x] Design approved, repo created
- [x] 1. Repo scaffold: solution, props, CI, docs, empty projects build
- [x] 2. Core: modules, managers, registries, config schema, ring buffer + tests
- [x] 3. Overlay + UI components + log panel; verified on test bed (in-game M2–M5 PASS on 2026-12-08)
- [x] 4. Config binding + hot-reload (`ReloadableMod`); verified with ScriptEngine (in-game M6, M7 PASS on 2026-12-08; ScriptEngine destroyed the old instance first)
- [x] 5. Helpers: ObjectFinder, SceneDumper, ReflectionDumper, SafePatch (in-game M8–M10 PASS on 2026-12-08)
- [x] 6. Game placeholder + "first day with a real build" docs
- [x] 7. Release workflow
- [x] 8. Docs pipeline (DocFX)
- [x] 9. Thorough docs (articles written; docs build locally; in-game checks M1–M10 and M3b all PASS on 2026-12-08; see the status page)
- [x] 10. Docs restructured on the Diátaxis model (tutorials, how-to, reference, explanation)
- [x] 11. Docs for adopters and mod makers, template CI, template verified on MageQuit (2026-12-08)
- [x] 12. Phase 3 content helpers (0.3.0 release candidate): `BundleLoader` (asset bundles from file, stream or embedded resource), `ContentRegistry` and `ReloadableMod.RegisterContent`/`Bundles`, docs, SampleMod content demo, manual check M13. Unit tests pass; M13 (bundle loading and content registry in a game) `NOT RUN`. Not yet tagged or published.

Known issues and deferred review items: [docfx/reference/status-and-known-issues.md](docfx/reference/status-and-known-issues.md).
