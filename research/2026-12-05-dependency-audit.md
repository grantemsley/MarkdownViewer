# Dependency audit

**Date:** 2026-12-05 | **Task:** [MV-42](https://tasks.emsley.ca/tasks/2083) |
**Branches:** `deps-2026-12` (the bumps), `markdig-1x-spike` (Markdig 1.6.0 on top)

Checked every pinned dependency against NuGet, npm and cdnjs, and against GHSA
and OSV.dev for advisories. `dotnet list package --vulnerable` and `npm audit`
were clean or are clean after the bumps. An NVD-only CVE with no GHSA/OSV
record would have been missed.

## Result

| Package | Was | Now (branch) | Latest | Advisories on the old pin | Action |
|---|---|---|---|---|---|
| mermaid (bundled, cdnjs fallback, exported HTML) | 10.9.1 | **10.9.8** | 12.4.1 | **Nine**, incl. three XSS / HTML injection | Bumped within 10.x; 12.x left for Grant (looks change) |
| highlight.js (bundled) | 11.10.0 | 11.12.0 | 11.12.0 | none (11.12 fixes two ReDoS without an advisory) | Bumped |
| highlight.js (exported HTML, cdnjs) | 11.9.0 | 11.12.0 | 11.12.0 | none | Bumped, now matches the bundle |
| github-markdown-css (bundled) | 5.9.0 | 5.9.0 | 5.9.0 | none | Already current (byte-identical to the 5.9.0 release) |
| Microsoft.Web.WebView2 | 1.0.3485.44 | 1.0.4370.26 | 1.0.4370.26 | none | Bumped |
| Velopack (+ `vpk` in `release.yml`) | 1.2.0 (vpk unpinned) | 1.2.161, vpk pinned 1.2.161 | 1.2.161 | none | Bumped and pinned together |
| WPF-UI | 4.3.0 | 4.3.0 | 4.3.0 | none | Current |
| Markdig | 0.37.0 | 0.37.0 (1.6.0 on `markdig-1x-spike`) | 1.6.0 | none | Spike ready; see below |
| xunit | 2.9.2 | 2.9.3 | 2.9.3 (last v2) | none | Bumped |
| xunit.runner.visualstudio | 2.8.2 | 4.0.2 | 4.0.2 | none | Bumped (still runs v2 tests) |
| Microsoft.NET.Test.Sdk | 17.11.1 | 18.12.0 | 18.12.0 | none | Bumped |
| vitest (dev) | 3.2.7 | 5.1.2 | 5.1.2 | GHSA-82fw-gwwq-j7x9 (no 3.x fix) | Bumped |
| jsdom (dev) | 26.1.0 | 26.1.0 | 31.0.1 | none | Left: major, no security reason |
| npm transitive (nanoid, postcss, source-map-js) | | `npm audit fix` | | several | Fixed |

Tests on `deps-2026-12`: 682 .NET (including [MV-43](https://tasks.emsley.ca/tasks/2084)'s,
merged in from `main`) and 60 JS green, `npm audit` 0, coverage collection still works.
The app was launched on the branch build: mermaid diagrams, syntax highlighting and
tables render as before.

## Notes per item

**mermaid.** 10.9.8 is the project's own 10.x backport release and fixes every
advisory that affects 10.9.1: XSS through sequence diagram labels
([GHSA-7rqq-prvp-x9jh](https://github.com/advisories/GHSA-7rqq-prvp-x9jh)), HTML
injection through state-diagram classDef
([GHSA-ghcm-xqfw-q4vr](https://github.com/advisories/GHSA-ghcm-xqfw-q4vr)), CSS
injection (three), prototype pollution (bundled DOMPurify
[GHSA-m4gq-x24j-jpmf](https://github.com/advisories/GHSA-m4gq-x24j-jpmf), and config),
and two DoS. Rendered Markdown and transcripts are untrusted input, so this is the
one bump that matters. Same UMD build and API, so nothing else changed. Moving to
11 or 12 changes how diagrams look (12 makes ELK the default layout and a new
default theme); that is a taste call, filed as a proposal.

**highlight.js.** The bundled file was byte-identical to cdnjs 11.10.0, and is now
cdnjs 11.12.0. The four bundled themes are unchanged between those versions.

**Velopack.** Same 1.2 line (patch numbers are build counts). The release workflow
installed `vpk` unpinned, so recent releases were already packed with vpk 1.2.161
against library 1.2.0, a pairing Velopack's docs say is unsupported. Both are now
1.2.161, with a comment to bump them together. 1.2.158 removed the bsdiff delta
fallback (zstd only), which installed clients already required, so updates from
installed v1.7.0 copies are unaffected. A local `vpk pack` with the workflow's
arguments produced Setup.exe, the full nupkg and a `releases.win.json` with the
same schema as the live v1.7.0 feed.

**Test packages.** The 4.0.2 runner targets xunit v1/v2/v3; Test.Sdk 18 drops only
netcoreapp3.1-era targets. Separately,
[CVE-2026-105544](https://github.com/dotnet/announcements/issues/517) (high, local
privilege: a forged `executionComplete.json` from another local user) is in the
VSTest bundled with the .NET SDK, not in these packages. The advisory lists fixed
10.0.1xx (10.0.115) and 10.0.4xx (10.0.404) SDKs and says nothing about 10.0.3xx,
which is what `global.json` (10.0.300, `latestFeature`) and this box (10.0.300,
10.0.302) use. CI's `setup-dotnet` takes the highest SDK `latestFeature` allows,
so it picks up fixes on its own; a dev box does not.

**vitest 5.** Node 22.12+ (CI runs Node 24). The suite needed no changes.

**jsdom 31.** Needs Node 22.22.2+ / 24.15+, rewrites the CSS engine and changes
parsing; no advisory pushes it. Filed as a proposal.

## Markdig 1.6.0 (`markdig-1x-spike`)

The 1.0 breaking changes removed only APIs this code does not use (`AutoRelNoFollow`,
`UseNoFollowLinks`, `EmphasisInline.IsDouble`, `CreateEmphasisInline`,
`ParseSetexHeadings`). To see what it changes in practice, about 3,000 real Markdown
files from this box were rendered through `MarkdownService` with both versions and
the HTML compared:

- 2,986 identical.
- 9 files: a pipe table directly under a paragraph line (no blank line between)
  now renders as a table instead of literal pipes. That is GFM behaviour, so an
  improvement.
- 2 files: a mermaid fence is now `<pre class="mermaid">` instead of
  `<div class="mermaid">`. bridge.js looks for `.mermaid` and mermaid renders
  either; the diagram looks the same in the app. One test asserted the `div`
  and was updated.
- 1 file: a `: ` line under a term now parses as a definition list.
- 1 file: a literal leading no-break space is kept (CommonMark treats NBSP as
  content, not indentation).
- **1 file rendered on 1.6.0 but threw on 0.37.0**: "Markdown elements in the input
  are too deeply nested". The app shows "Render error: ..." instead of the note.
  Minimal shape: ~27 pipe-table rows with no header row. A regression test is on
  the branch.

Tests on the spike: 683 green. Recommendation: merge it after `deps-2026-12`.

## Found on the way: a document Markdig 1.6 still cannot render

Running ~790 recent transcripts through the app's full path (`ToMarkdown` then
`Render`) found one that fails on both 0.37 and 1.6 with the same depth error, so
the whole transcript shows "Render error". Synthetic repro, plain `Markdown.ToHtml`
with no extensions:

    for 130 lines:  [12:34:56][I][main:123]: step N done

(a pasted device log). 100 lines render; 130 throw. Filed as a proposed task for an
app-side fallback; a draft upstream issue is below for Grant to post if he wants.

### Draft upstream issue (xoofx/markdig), not posted

> **Title:** ArgumentException "too deeply nested" on consecutive lines of
> bracketed log output
>
> Markdig 1.6.0 (also 0.37.0). `Markdown.ToHtml(input)` with the default pipeline
> throws `ArgumentException: Markdown elements in the input are too deeply nested -
> depth limit exceeded` when a paragraph holds about 130 lines of the form
> `[12:34:56][I][main:123]: step N done`. 100 such lines render. The input has no
> real nesting; it looks like each `[a][b]` pair (a possible full reference link)
> adds a level that is never closed. Repro (C#):
>
>     var sb = new StringBuilder();
>     for (var i = 0; i < 130; i++) sb.Append($"[12:34:56][I][main:123]: step {i} done\n");
>     Markdown.ToHtml(sb.ToString()); // throws
>
> Expected: the lines render as text (no reference definitions exist), as they do
> at 100 lines.
