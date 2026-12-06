using System.Linq;
using MarkdownViewer.Services;
using Xunit;

namespace MarkdownViewer.Tests;

public class MarkdownServiceTests
{
    [Fact]
    public void Render_SurfacesYamlFrontmatter_InCollapsedDetails()
    {
        var src = "---\ntitle: Surfaced\nauthor: Me\n---\n# Visible\n\nBody.";
        var result = MarkdownService.Render(src, showLineNumbers: false);

        // Surfaced in a collapsed <details>, not dumped into the body and not
        // dropped entirely. The fence lines are stripped; the YAML body shows.
        Assert.Contains("<details class=\"frontmatter\">", result.Html);
        Assert.Contains("<summary>Frontmatter</summary>", result.Html);
        Assert.Contains("title: Surfaced", result.Html);
        Assert.Contains("author: Me", result.Html);
        // The details block precedes the rendered body.
        Assert.True(result.Html.IndexOf("frontmatter") < result.Html.IndexOf("Visible"));
        Assert.Contains("Visible", result.Html);
    }

    [Fact]
    public void Render_NoFrontmatter_EmitsNoDetailsBlock()
    {
        var result = MarkdownService.Render("# Just a heading\n\nText.", showLineNumbers: false);

        Assert.DoesNotContain("class=\"frontmatter\"", result.Html);
    }

    [Fact]
    public void Render_CustomTag_Inline_BecomesChip()
    {
        var result = MarkdownService.Render("Wrapped: <example>Hi</example>.", showLineNumbers: false);

        // The tag is surfaced as an escaped chip, not passed through as a live
        // element. Equal open/close chips keeps the DOM balanced.
        Assert.Contains("<span class=\"custom-tag\">&lt;example&gt;</span>", result.Html);
        Assert.Contains("<span class=\"custom-tag\">&lt;/example&gt;</span>", result.Html);
        Assert.Contains("Hi", result.Html);
        // No raw, browser-parseable custom element survives.
        Assert.DoesNotContain("<example>", result.Html);
        Assert.DoesNotContain("</example>", result.Html);
    }

    [Fact]
    public void Render_CustomTag_HighlightOff_IsDropped()
    {
        var result = MarkdownService.Render("Wrapped: <example>Hi</example>.",
            showLineNumbers: false, highlightCustomTags: false);

        Assert.DoesNotContain("custom-tag", result.Html);
        Assert.DoesNotContain("example", result.Html);
        Assert.Contains("Hi", result.Html);
    }

    [Fact]
    public void Render_ContiguousCustomTagBlock_DoesNotLeakRawElement()
    {
        // Regression: a contiguous (no blank line) custom-tag block is one raw
        // HTML block, so a tag mentioned inside used to reach the browser raw
        // and open an element that swallowed the rest of the document.
        var src = "<example>\nMentioning `<example>` in text.\n</example>\n\nafter";
        var result = MarkdownService.Render(src, showLineNumbers: false);

        Assert.DoesNotContain("<example>", result.Html);
        Assert.DoesNotContain("</example>", result.Html);
        // Content after the block is not swallowed into a dangling element.
        Assert.Contains("<p>after</p>", result.Html);
    }

    [Fact]
    public void Render_StandardRawHtml_IsPreserved()
    {
        var result = MarkdownService.Render("<div class=\"x\">\n\nhi\n\n</div>", showLineNumbers: false);

        Assert.Contains("<div class=\"x\">", result.Html);
        Assert.Contains("</div>", result.Html);
        Assert.DoesNotContain("custom-tag", result.Html);
    }

    [Fact]
    public void Render_ExtractsHeadings_WithSlug()
    {
        var src = "# Hello World\n\n## Sub Section\n\n### Deeper Heading";
        var result = MarkdownService.Render(src, showLineNumbers: false);

        Assert.Equal(3, result.Headings.Count);
        Assert.Equal(1, result.Headings[0].Level);
        Assert.Equal("Hello World", result.Headings[0].Text);
        Assert.Equal("hello-world", result.Headings[0].Id);
        Assert.Equal(2, result.Headings[1].Level);
        Assert.Equal("sub-section", result.Headings[1].Id);
        Assert.Equal(3, result.Headings[2].Level);
        Assert.Equal("deeper-heading", result.Headings[2].Id);
    }

    [Fact]
    public void Render_HeadingWithCodeSpans_KeepsCodeTextInOutline()
    {
        var src = "## `rt-config-pull.ps1` fails partway and `rt-config/README.md` disappears";
        var result = MarkdownService.Render(src, showLineNumbers: false);

        Assert.Single(result.Headings);
        Assert.Equal("rt-config-pull.ps1 fails partway and rt-config/README.md disappears",
            result.Headings[0].Text);
    }

    [Fact]
    public void Render_MathDoubleDollar_ProducesMathClass()
    {
        var src = "Some math: $$x^2 + y^2 = z^2$$";
        var result = MarkdownService.Render(src, showLineNumbers: false);

        Assert.Contains("math", result.Html);
    }

    [Fact]
    public void Render_FencedMermaid_BecomesMermaidBlock()
    {
        // bridge.js queries `.mermaid` to find diagrams and mermaid.run()
        // renders any element with that class. Markdig 1.x's UseDiagrams emits
        // <pre class="mermaid"> (0.x emitted a div), with the source written
        // raw and not wrapped in <code>, which is what mermaid reads.
        var src = "```mermaid\ngraph TD; A-->B;\n```";
        var result = MarkdownService.Render(src, showLineNumbers: false);

        Assert.Contains("<pre class=\"mermaid\">graph TD; A-->B;", result.Html);
        Assert.DoesNotContain("<code", result.Html);
    }

    [Fact]
    public void Render_ManyHeaderlessPipeRows_DoesNotThrow()
    {
        // Markdig 0.37 threw "too deeply nested" on ~27 pipe rows with no
        // header row (seen in a real note), so the app showed "Render error"
        // instead of the document. Fixed upstream by Markdig 1.x.
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < 40; i++)
            sb.Append("| `aa_bb` / `cc_dd` | 99 / 9 | 9.9 / 9.9 | 9ab9 / 9a9a |\n");
        sb.Append("Trailing text: `aa_bb`.\n");

        var result = MarkdownService.Render(sb.ToString(), showLineNumbers: false);

        Assert.Contains("Trailing text", result.Html);
    }

    [Fact]
    public void Render_WithLineNumbers_AnnotatesTopLevelBlocks()
    {
        var src = "# Heading\n\nParagraph here.\n\n```\ncode\n```\n";
        var result = MarkdownService.Render(src, showLineNumbers: true);

        Assert.Contains("md-block", result.Html);
        Assert.Contains("data-line=\"1\"", result.Html);
        Assert.Contains("data-line=\"3\"", result.Html);
        Assert.Contains("data-line=\"5\"", result.Html);
    }

    [Fact]
    public void Render_WithoutLineNumbers_DoesNotAnnotateBlocks()
    {
        var src = "# Heading\n\nParagraph.";
        var result = MarkdownService.Render(src, showLineNumbers: false);

        Assert.DoesNotContain("md-block", result.Html);
        Assert.DoesNotContain("data-line", result.Html);
    }

    [Fact]
    public void Render_Tables_ProduceTableHtml()
    {
        var src = "| a | b |\n|---|---|\n| 1 | 2 |";
        var result = MarkdownService.Render(src, showLineNumbers: false);

        Assert.Contains("<table", result.Html);
        Assert.Contains("<th", result.Html);
        Assert.Contains("<td", result.Html);
    }

    [Fact]
    public void Render_TaskLists_RenderCheckboxes()
    {
        var src = "- [x] done\n- [ ] todo";
        var result = MarkdownService.Render(src, showLineNumbers: false);

        Assert.Contains("type=\"checkbox\"", result.Html);
    }

    [Fact]
    public void Render_EmptySource_ProducesEmptyHtml()
    {
        var result = MarkdownService.Render("", showLineNumbers: false);

        Assert.Equal("", result.Html.Trim());
        Assert.Empty(result.Headings);
    }

    [Fact]
    public void Render_SlugCollapsesPunctuation()
    {
        var src = "## What's up, doc?";
        var result = MarkdownService.Render(src, showLineNumbers: false);

        var id = result.Headings.Single().Id;
        Assert.DoesNotContain("'", id);
        Assert.DoesNotContain("?", id);
        Assert.DoesNotContain(",", id);
    }
}
