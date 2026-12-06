# Test coverage, measured

**Date:** 2026-12-05 · **Task:** [MV-43](https://tasks.emsley.ca/tasks/2084)

## How to measure

.NET: `coverlet.collector` is now referenced by the test project, so

    dotnet test MarkdownViewer.sln --collect:"XPlat Code Coverage"

writes a Cobertura `coverage.cobertura.xml` under `TestResults/`. CI does not
collect it (no change to the workflows).

JS: not measurable with the current harness. `tests/js/harness.js` runs
`bridge.js` through `window.eval` inside JSDOM, which V8 coverage cannot attribute
to the file (`@vitest/coverage-v8` reports nothing for it). Getting a number would
mean instrumenting the source in the harness first (istanbul), which is not worth
it for one file. Instead: every host-to-page message type `bridge.js` handles
(`setDoc`, `setPrefs`, `print`, `transcriptJson`, `scrollToHeading`,
`scrollToMark`) has at least two tests.

## Before and after (.NET, on `main`)

| Area | Lines before | Lines after | Branches before | Branches after |
|---|---|---|---|---|
| `VaultPaths` (vault path-escape guard) | 81.5% | 100% | 81.2% | 87.5% |
| `WebAssetProvider` | 80.9% | 100% | 61.3% | 98.4% |
| `VaultService` | 60.7% | 67.3% | 44.7% | 52.3% |
| `SettingsService` | 81.8% | higher (save failure paths) | 87.5% | |
| Whole assembly | 50.0% | 51.0% | 47.8% | 49.2% |

Test count 654 to 682 (+28). The whole-assembly figure is dominated by WPF code
that is deliberately untested (below); the pure services were already high:
`TranscriptService` 97%, `BridgeMessages` 98%, `HtmlExporter` 98%, `ContentRouter`
96%, `LinkRouter` 96%, `WikiLinkResolver` 95%, `FileSearchService` 91%,
`MarkdownService` 90%, and `TabManager`, `TreeReconciler`, `TreeSorter`,
`TreeFilter`, `OutlineBuilder`, `UrlRewriter`, `VaultUrlScheme`, `AppSettings` at 100%.

## What was added

- `VaultPathsTests`: a path naming the root itself (`.`, `sub/..`) resolves to the
  root; NUL and other invalid characters never resolve outside the root;
  `AbsoluteWithinRoot` refuses a path with a NUL.
- `VaultServiceTests`: `ResortAll` reorders loaded folders, keeps folders above
  files and moves nodes rather than rebuilding them; `SetSort` holds a copy, not
  the caller's object; `OpenAsync` scans and raises `TreeChanged` once, clears the
  vault for a missing folder, and loses to a newer synchronous `Open` (the
  generation guard); `CaptureGeneration`/`IsCurrentGeneration`; extended-length
  UNC paths count as network paths.
- `WebAssetProviderTests`: every remaining `ContentType` extension arm.
- `SettingsServiceTests`: a save to an unwritable path is swallowed; a save leaves
  no `.tmp` behind.

No bugs found by the new tests.

## Deliberately left uncovered

- `MainWindow`, `PreferencesWindow`, `App`, `Converters`, `ViewModels`, `UiPrefs`,
  `FileIconProvider`: WPF/WebView2 or shell32 glue. Tests must not instantiate WPF
  controls (`plans/finished/ci.md`), and `decisions/2026-07-16-no-bridge-refactor-for-testability.md`
  rules out restructuring them to make them testable.
- `VaultService` watcher, debounce and network polling (`OnFs*`, `Flush`,
  `ReconcileFolder`, `PollOnce`): timing-dependent FileSystemWatcher behaviour,
  excluded since `plans/finished/testing.md`. The reconcile logic underneath is
  covered through `TreeReconciler` (100%).
- `UpdateService.CheckAsync` and `VelopackUpdater`: network and installer calls on
  a static `HttpClient` / Velopack manager. The pure helpers (version parsing,
  `IsCheckDue`) are tested; covering the rest needs the refactor the decision rules out.
- `WindowsIntegrationService`, `AccentPalette.ReadPalette`, `SingleInstanceServer`:
  registry writes and named pipes on the real user profile.
- `MarkdownService.Slug`: a fallback for a heading with no auto-identifier; the
  pipeline's auto-identifiers always set one, so it is effectively unreachable.
- `TranscriptService`: its few remaining gaps are covered by the tests on the
  `transcript-drift-2026-12` and `review-v1.7.0` branches
  ([MV-40](https://tasks.emsley.ca/tasks/2081), [MV-41](https://tasks.emsley.ca/tasks/2082)),
  so none were added here to keep the merge clean.
