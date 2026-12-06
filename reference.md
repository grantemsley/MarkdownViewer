# MarkdownViewer - Reference

Stable facts about the project. Volatile state (unpushed commits, current version target)
lives in `.claude/notes.md` and the active plan, not here.

## Repository

- **GitHub:** `grantemsley/MarkdownViewer` (public). This box is not signed in to
  GitHub: commit and tag here, Grant pushes from his machine.
- **CI:** GitHub Actions on `windows-2025` (`checkout v6`, `setup-dotnet v5`,
  `setup-node v4`, `action-gh-release v3`). `ci.yml` runs the .NET and JS test suites
  on every push to `main` and on pull requests. `release.yml` runs on a `v*` tag push:
  .NET tests, then builds and publishes the release. Tags must be 3-part semver
  (`vX.Y.Z`), since the version is also the Velopack package version.
- **Release assets** (all framework-dependent; .NET 10 Desktop Runtime + WebView2):
  - `MarkdownViewer.exe`: portable single-file exe. Does not self-update; the banner
    links to the release page.
  - `MarkdownViewer-win-Setup.exe`: Velopack per-user installer (bootstraps the
    .NET 10 Desktop Runtime and WebView2 if missing), plus the full/delta `.nupkg`
    update packages and `releases.win.json` feed that installed copies update from.
    See `decisions/2026-07-18-velopack-installer-auto-updates.md`.
- **SDK:** pinned in `global.json` (`10.0.300`, `rollForward: latestFeature`).

## Architecture

| Layer | Component | Notes |
|---|---|---|
| Native shell | `MainWindow` (WPF, `ui:FluentWindow`) | Thin view; delegates tab decisions to `TabManager` |
| Tab logic | `TabManager`, `TabState`, `TabSession` | Pure, UI-agnostic; unit-tested |
| Per-tab runtime | `TabRuntime`, `VaultService` | One `VaultService` per tab; events gated to active tab only. Lazy one-level-at-a-time tree scan, debounced watcher, polling for network folders (`DirectorySignature`) |
| Content routing | `ContentRouter` | Extension to `ViewerKind` (markdown, `.jsonl` transcript, PDF/HTML raw browser, image, text, binary) |
| Rendering | `DocumentRenderer`, `MarkdownService` (Markdig), `UrlRewriter`, `OutlineBuilder` | Pure; produces HTML + outline headings for one file |
| Transcripts | `TranscriptService` | `.jsonl` to filterable markdown; per-block JSON loads on demand by line number (`decisions/2026-10-28-transcript-json-on-demand.md`) |
| Links | `LinkRouter`, `WikiLinkResolver` | Navigation decisions; Obsidian-style `[[wiki links]]` |
| Search | `FileSearchService` | Folder-tree name + content search, streamed, parallel, size-capped |
| Export | `HtmlExporter` | Standalone HTML (export / open in browser); transcript JSON embedded |
| Content view | Shared `WebView2` + `WebAssets/` (`render.html`, `bridge.js`, `reader.css`, `lib/`) | Single instance shared across all tabs; assets embedded in the exe (`WebAssetProvider`) |
| Host/page messages | `BridgeMessages` | Typed messages both ways between `MainWindow` and `bridge.js` |
| Vault serving | `app.local/__vault/` (`VaultUrlScheme`, `VaultPaths`) | Same-origin; serves images, PDFs, embedded resources; refuses paths outside the vault |
| Update check | `UpdateService` | Detection: GitHub Releases API, banner, throttled to once per 24h (`CheckInterval`) |
| Update apply | `VelopackUpdater` | Installed copies: Download applies the update in place and restarts. Portable: opens the release page |
| Settings | `SettingsService`, `AppSettings` | Schema-versioned; wipe-and-default on mismatch (no migration) |
| Single-instance | `SingleInstanceServer` | Named mutex + named pipe; second launch routes to owner |
| Shell integration | `WindowsIntegrationService` | Per-user (HKCU) `.md`/`.jsonl` associations and folder "Open in MarkdownViewer" verb |

## Test suite

Two suites, both run by CI:

- **.NET** (`tests/MarkdownViewer.Tests/`, xUnit): `.\test.ps1` (wraps `dotnet test
  MarkdownViewer.sln`). 654 tests as of 2026-12-05. Pure services only; tests must not
  instantiate WPF controls or need a desktop session.
- **JS** (`tests/js/`, vitest + jsdom): `npm test` there. 60 tests as of 2026-12-05,
  characterizing `bridge.js` and place-marker anchoring.

WPF/WebView2 behavior is verified by hand (or by UIA, see `.claude/notes.md` history).

## Key settings

`%APPDATA%\MarkdownViewer\settings.json`, model in `src/Models/AppSettings.cs`.

- `schemaVersion` - currently `2`; bumped on any breaking shape change; a mismatch
  wipes to defaults on load
- `tabs.enabled` - tabs on/off (default on; read at startup, takes effect next launch)
- `singleInstance.enabled` - reuse one window (default on; next launch)
- `updates.checkForUpdates`, `updates.dismissedVersion`, `updates.lastCheckUtc` -
  update banner; `UpdateService.CheckInterval` is the 24h throttle
- `reading.bodyStyle` - `"win11"` (default) or `"github"`
- `reading.highlightCustomTags` - outline non-standard HTML tags (`<example>`,
  `<thinking>`) in rendered content so their boundaries show (default on)
- `transcripts.visibleCategories` - transcript chip state, including the `raw` (JSON)
  chip; missing keys fall back to the renderer's defaults
- `search.*` - folder search limits (size cap, extensions, skipped folders, parallelism)

## Theming stack (as of `plans/finished/theming.md` T4; T5 abandoned 2026-10-04)

| Surface | Stack |
|---|---|
| Native shell | WPF-UI 4.3.0 (`Wpf.Ui` NuGet); `FluentWindow` + Mica; `SystemThemeWatcher` |
| WebView2 content | `reader.css` tokens (Win11 style) or `lib/github-markdown-light/dark.css` (GitHub style) |
