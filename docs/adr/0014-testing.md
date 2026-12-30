# 0014 Test strategy

Status: accepted

- .NET: xUnit v3 (package `xunit.v3` 4.x) on Microsoft Testing Platform v2, enabled for `dotnet test` in `global.json`. Unit tests cover services and helpers; integration tests use `WebApplicationFactory` for pages, headers, cookies, the hub guard and compression.
- JavaScript: Vitest in Node tests the pure exports of each module. DOM, IndexedDB, canvas and WebSocket behaviour is covered by Playwright, so no DOM library is installed.
- End to end: Playwright .NET in a local image that `test-e2e.sh` builds from `mcr.microsoft.com/playwright/dotnet:v<version>-noble` (browsers, but an older SDK) and `/usr/share/dotnet` of `mcr.microsoft.com/dotnet/sdk:<channel>`. The versions come from `Directory.Packages.props` and `global.json` only. The app is published and run inside the same container on localhost, in Production mode with relaxed limits (postcards included) and the server latency probe off. A second copy on port 5081 runs with `SlotDrawSymbols=7` so every spin is a jackpot (`CHAOS_RIGGED_URL`); browser requests to other sites are aborted by Playwright routes. It is started from the source copy, not its publish folder, like velixir starts it. The app log is printed when tests fail and kept in `artifacts/e2e/app.log`.
- End-to-end tests run serially (`[assembly: Parallelization(Mode = ParallelMode.None)]`) because they share one server's board, canvas and slot machine. `CollectionBehavior.DisableTestParallelization` is obsolete in xUnit v3 4.x.
- End-to-end tests must pass in any order. xUnit sorts by a hash that includes the assembly path, so a new target framework reorders them. `CanvasTests` waits out the 1 s reset cooldown before every reset it relies on.
- `WaitForFunctionAsync` does not await async predicates, so IndexedDB checks poll `EvaluateAsync` instead.
- Coverage is reported (Cobertura for .NET and JavaScript) with no threshold.
- Test projects use the default analyzer set; the app uses the recommended set. Warnings are errors everywhere.
