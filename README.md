# MarkdownViewer

**A fast, no-friction Windows reader for folders full of Markdown — and for Claude Code transcripts.** Point it at a folder, click a file, read. That's the whole app.

![MarkdownViewer rendering a Markdown file with a Mermaid diagram and syntax-highlighted code](screenshots/rendering.png)

`Windows 11` · `.NET 10` · `WPF + WebView2` · `100% vibe-coded` 🤖

---

## ⚠️ First, the honest part: this is entirely vibe-coded

I did not write this. I have not *read* this.

Every line of C#, XAML, CSS, and JavaScript in this repo was produced by Claude. I described what I wanted, looked at the running app, said "no, the find bar should float" or "dark mode selection is unreadable," and Claude changed the code. I reviewed the **behavior**, never the **source**.

I think of it the way I think of a compiler: I write the high-level intent, a machine emits the implementation, and I judge the result by whether it runs correctly — not by reading the assembly it spat out. The C# *is* the assembly here. I'm sure it's fine. I haven't looked. I'm not going to.

So:

- 🧠 **Architecture decisions?** Claude's.
- 🧪 **The 700-odd passing tests** (654 .NET + 60 JavaScript, as of v1.7.0)? Claude wrote them. I have not read those either. They're green, which I choose to find reassuring.
- 🐛 **Bugs?** Statistically certain. Found by using it, not by auditing it.
- 📚 **The very detailed design docs in this repo** (`plans/finished/markdownviewer.md`, `theming.md`, `transcripts.md`, and the `decisions/` folder)? Also Claude's. They're more thorough than docs I'd write for code I *had* read.

If that makes you twitch, this is your exit. No hard feelings.

## Should you use this? Probably not.

Let me be clear: I'm not pitching this to you. It's a personal tool that happens to live in a public repo.

It is **perfect for my workflow** — I read a lot of Markdown notes and a lot of Claude Code session transcripts on Windows, and nothing off-the-shelf did both the way I wanted. So I had one built. It does exactly what *I* need.

Your workflow is not my workflow. You probably want one of the many mature, human-authored Markdown viewers maintained by people who can confidently tell you what happens on line 200. That's a real and good preference. Go enjoy it.

But if you're still reading, here's what it actually does.

## What it actually does

### Renders Markdown the way you'd hope

![The Markdown cheatsheet rendered — tables, emphasis, inline code, links](screenshots/cheatsheet.png)

Full GitHub-Flavored Markdown via [Markdig](https://github.com/xoofx/markdig):

- **Tables, task lists, footnotes, definition lists, autolinks, abbreviations** — the whole GFM kit.
- **Wiki links** (`[[Note]]`, `[[Note|text]]`, `[[Note#Heading]]`), Obsidian-style: resolved by name anywhere in the open folder.
- **Mermaid diagrams**, rendered inline (bundled locally — works with the network unplugged).
- **Syntax highlighting** via highlight.js, also bundled, also no CDN.
- **Math syntax** is recognized — though I'll be honest, KaTeX isn't wired up yet, so `$E = mc^2$` currently renders plain. It's on the list. (The list is also Claude's.)
- YAML frontmatter is quietly stripped instead of dumped on screen as `--- title: ... ---`.

### Reads Claude Code transcripts as a real conversation

This is the feature I actually built it for.

![A .jsonl Claude Code transcript rendered as a chat, with filter chips and a session-info header](screenshots/transcript.png)

Drop a `.jsonl` Claude Code transcript in any folder and it renders as a readable chat instead of one-line-per-record JSON soup:

- A **session header** with model, branch, version, and session ID.
- **Conversation shown by default**, with tool calls, thinking blocks, hook output, skill listings, and MCP noise tucked behind **filter chips** at the top — toggle on only what you want to see.
- Tool calls pair their input with their output and collapse into tidy `<details>` blocks. JSON output is pretty-printed, and a tool's file path (Read, Edit, Write...) is a link: click it to open that file, if it's inside the open folder.
- **Every record type is shown somewhere.** System messages (away summaries, API errors, compactions), messages typed mid-turn, agent hand-backs, the context Claude Code injected (CLAUDE.md files, edited-file notes), hook runs and the raw API request records each get a chip. The rest (agent name, mode, permission mode, title and other one-liners) lands under **noise** as a one-line summary that expands to its JSON. Text that's stored as a "user" message but wasn't typed by you (skill bodies, compaction summaries, other sessions' messages, command plumbing) is filed under those chips too, so the conversation and outline hold only real turns; a slash command you ran shows as the command itself.
- A **JSON** chip adds a `{ } JSON` expander to every block, showing the record(s) it came from. The JSON loads when you open it, so a big transcript doesn't render every record twice.
- **Images render inline.** Base64 images in the transcript — screenshots from computer-use tool results, pasted images — show as actual pictures instead of the screenful of encoded text they used to dump. One that can't be shown leaves an `[image]` placeholder.
- Your filter choices persist between files, and **all / none / hide noise** buttons flip whole groups at once.

### Opens basically anything you click

![A PDF open in the embedded WebView2 viewer](screenshots/pdf.png)

It's a Markdown viewer that doesn't sulk when you click a non-Markdown file. A content router picks the right viewer by extension:

| You click… | You get… |
|---|---|
| `.md` `.markdown` `.mdown` `.mkd` | The Markdown renderer above |
| `.jsonl` | The transcript chat view above |
| `.pdf` | WebView2's native PDF viewer (shown here); the last two stay loaded, so switching back is instant |
| `.html` `.htm` `.xhtml` | Rendered in the embedded browser (sandboxed: scripts don't run) |
| images | Inline, on a checkerboard background |
| `.ps1` `.py` `.cs` `.json` … | Plain-text viewer with syntax highlighting |
| anything binary | A polite placeholder instead of a screenful of `�` |

### …and a pile of quality-of-life stuff

- 🔁 **Live reload.** Edit a note in another app and the view updates — even when MarkdownViewer isn't focused. Backed by a `FileSystemWatcher`; your scroll position is preserved. Folders on a network share are polled as well, since SMB change notifications go missing between machines — expect a few seconds' lag there rather than the instant local update. Folders reached through a junction or symlink update live too.
- 🖨️ **Print** (`Ctrl+P` or right-click) the whole document, not just the visible part; a dark view prints in light.
- 🌐 **Export rendered HTML** (right-click) saves the rendered page as a standalone `.html` file, or **opens it in your default browser**. Transcripts keep their filter chips and JSON expanders. The exported file loads highlight.js and Mermaid from a CDN, so code colours and diagrams need a network connection there.
- 🔍 **Find in page** (`Ctrl+F`), floating over the content, powered by WebView2's native find.
- 🔎 **Search the whole folder tree** (`Ctrl+Shift+F`) — not just the open file. Matches file **names and contents**, streams hits into the sidebar as it walks, and doesn't choke on a big tree over an SMB share (it reads only text files under a size cap; the extensions, size limit, and skipped folders are all tunable in Preferences). Click a hit to open the file and land on the match.
- 📑 **Tabs, if you want them** — each keeps its own folder, open file, and outline; middle-click a file or folder in the sidebar, or a folder in the Open menu (or `Ctrl+T`), to open one, `Ctrl+Tab` to cycle, drag a tab to reorder. The `+` sits right after the last tab; when they overflow the strip, scroll it with the arrows at the right or the mouse wheel. On by default; switch them off in Preferences for the old single-pane feel.
- 📍 **Place marker** — click in the margin left of the text to drop a "I stopped here" bar on that paragraph, list item, or code block (click again to clear, `Ctrl+G` to jump back). One per file, shared across tabs, and it stays on the same spot when the file is edited or reloaded from disk. In-memory only: it doesn't survive closing the app.
- 🧾 **View source** (`Ctrl+U` or the **Source** button in the path bar) flips a markdown file to its raw text, for copying a passage with its formatting intact; the same button flips it back.
- 🗂️ **Folder tree + document outline** in a resizable sidebar. The outline is built from the headings of whatever you're reading. Right-click a file or folder to **copy its path relative to the open folder**.
- 🎨 **Fluent / Mica chrome** that follows your Windows light/dark setting and accent color automatically. Pick a **Win11** or **GitHub** body style for the rendered content.
- 🚪 **Several ways in:** command-line arg, drag-and-drop, an Explorer right-click "Open in MarkdownViewer," and optional `.md` / `.jsonl` file associations.
- 💾 **Remembers where you were** — last folder, last file, window position, pinned and recent folders.
- ⌨️ **Keyboard shortcuts** for everything you'd expect (see below).

## Install

Two ways to get it, both from [GitHub Releases](https://github.com/grantemsley/MarkdownViewer/releases/latest):

- **`MarkdownViewer-win-Setup.exe` (recommended)** - per-user install, no
  admin needed. Creates Start Menu and Desktop shortcuts, pulls in the .NET
  Desktop Runtime and WebView2 Runtime if the machine lacks them, and keeps
  itself current: when a new version comes out the app shows a banner, and
  one click on **Download** updates and restarts it in place. The installer
  is unsigned, so Windows SmartScreen shows an "unknown publisher" warning
  the first time you run it - click *More info*, then *Run anyway*. That
  prompt is a one-time thing; in-app updates never hit it.
- **`MarkdownViewer.exe` (portable)** - the same app as a single file, run
  from anywhere, no installer. It does **not** auto-update: the banner
  still tells you when a new version exists, but Download takes you to the
  release page to fetch the new exe yourself. Needs the **.NET 10 Desktop
  Runtime** and **WebView2 Runtime** already on the machine (both ship with
  Windows 11).

Already running an older portable exe? Run the Setup once and switch to the
installed copy - the old exe keeps working, it just never updates itself.

## Build / run from source

Requires the **.NET 10 SDK** and the **WebView2 Runtime** (preinstalled on Windows 11).

```powershell
# Build
dotnet build src\MarkdownViewer.csproj -c Release

# Run the tests Claude wrote and I did not read
.\test.ps1

# Publish a small single-file exe (needs the .NET 10 Desktop Runtime on the target)
dotnet publish src\MarkdownViewer.csproj -c Release -r win-x64 `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    --self-contained false `
    -o publish
```

Then:

```powershell
.\MarkdownViewer.exe                    # reopen last folder + file
.\MarkdownViewer.exe C:\Notes           # open a folder
.\MarkdownViewer.exe C:\Notes\foo.md    # open the folder, select the file
```

**Explorer integration** (optional) lives in the app, not a script. Open
**Preferences** (`Ctrl+,`) → **Windows integration** and flip on:

- **Open .md and .jsonl files with MarkdownViewer** — adds it to the *Open with*
  list and registers its icon.
- **Add "Open in MarkdownViewer" to the folder right-click menu.**

Both are per-user (no admin) and reversible from the same toggles. To make it the
*default* for a type, Windows still makes you confirm: right-click a file →
*Open with → Choose another app → tick "Always."*

## Keyboard shortcuts

| Key | Action |
|---|---|
| `Ctrl+O` | Open folder |
| `Ctrl+T` | New tab |
| `Ctrl+W` | Close tab |
| `Ctrl+Tab` / `Ctrl+Shift+Tab` | Next / previous tab |
| `Ctrl+F` | Find in page |
| `Ctrl+Shift+F` | Search across the folder tree |
| `Ctrl+,` | Preferences |
| `Ctrl+B` | Toggle sidebar |
| `Ctrl+G` | Jump to the place marker |
| `Ctrl+P` | Print (dark views print in light) |
| `Ctrl+U` | Toggle markdown source / rendered view |
| `Ctrl+1` / `Ctrl+2` | Focus folder tree / outline |
| `Ctrl+R` / `F5` | Reload current file |
| `Esc` | Close find bar |
| `Ctrl++` / `Ctrl+-` / `Ctrl+0` | Font size |

## The stack (that I did not write)

C# on .NET 10, a WPF shell with [WPF-UI](https://github.com/lepoco/wpfui) for the Fluent/Mica look, and a single Microsoft Edge **WebView2** filling the content pane. Markdown is [Markdig](https://github.com/xoofx/markdig); diagrams are [Mermaid](https://mermaid.js.org/); code highlighting is [highlight.js](https://highlightjs.org/). Mermaid and highlight.js are bundled locally, so the app makes no CDN calls (only an exported HTML file fetches them from a CDN). Settings live in `%APPDATA%\MarkdownViewer\settings.json`.

Windows 11 only. No Mac, no Linux, no plans for either.

## License

[MIT](LICENSE) — do whatever you want with it. It's vibe-coded; I can hardly claim it as craftsmanship. If it breaks, you get to keep both pieces.
