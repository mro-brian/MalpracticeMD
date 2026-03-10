using System.Text.RegularExpressions;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.CodeCompletion;

namespace MalpracticeMD.Editor;

public partial class MarkdownCompletionProvider
{
    private CompletionWindow? _completionWindow;
    private readonly TextEditor _editor;

    public MarkdownCompletionProvider(TextEditor editor)
    {
        _editor = editor;
    }

    public void ShowCompletions(string triggerChar)
    {
        _completionWindow?.Close();

        var completions = GetCompletions(triggerChar);
        if (completions.Count == 0) return;

        _completionWindow = new CompletionWindow(_editor.TextArea);
        var data = _completionWindow.CompletionList.CompletionData;
        foreach (var item in completions)
            data.Add(item);

        _completionWindow.Show();
        _completionWindow.Closed += (_, _) => _completionWindow = null;
    }

    public void ShowHeadingCompletions()
    {
        _completionWindow?.Close();

        var headings = ExtractHeadings();
        if (headings.Count == 0) return;

        _completionWindow = new CompletionWindow(_editor.TextArea);
        var data = _completionWindow.CompletionList.CompletionData;
        foreach (var h in headings)
        {
            var anchor = HeadingToAnchor(h);
            data.Add(new MarkdownCompletionData(
                $"#{anchor}", $"Link to: {h}", $"#{anchor})"));
        }

        _completionWindow.Show();
        _completionWindow.Closed += (_, _) => _completionWindow = null;
    }

    private List<MarkdownCompletionData> GetCompletions(string trigger)
    {
        var list = new List<MarkdownCompletionData>();

        if (trigger == "[")
        {
            list.Add(new MarkdownCompletionData("[Link](url)", "Insert link", "[](url)", -5));
            list.Add(new MarkdownCompletionData("![Image](url)", "Insert image", "![](url)", -5));
            list.Add(new MarkdownCompletionData("[^footnote]", "Insert footnote", "[^]", -1));
        }
        else if (trigger == "`")
        {
            list.Add(new MarkdownCompletionData("`inline code`", "Inline code", "``", -1));
            list.Add(new MarkdownCompletionData("```code block```", "Fenced code block", "``\n\n```", -5));
        }
        else if (trigger == "#")
        {
            list.Add(new MarkdownCompletionData("# Heading 1", "Heading level 1", "# "));
            list.Add(new MarkdownCompletionData("## Heading 2", "Heading level 2", "## "));
            list.Add(new MarkdownCompletionData("### Heading 3", "Heading level 3", "### "));
            list.Add(new MarkdownCompletionData("#### Heading 4", "Heading level 4", "#### "));
        }
        else if (trigger == "-")
        {
            list.Add(new MarkdownCompletionData("- [ ] Task", "Task list item", "- [ ] "));
            list.Add(new MarkdownCompletionData("---", "Horizontal rule", "---\n"));
        }
        else if (trigger == "|")
        {
            list.Add(new MarkdownCompletionData("| Table |", "Insert table",
                "| Column 1 | Column 2 | Column 3 |\n| --- | --- | --- |\n| Cell | Cell | Cell |", 0));
        }

        return list;
    }

    private List<string> ExtractHeadings()
    {
        var headings = new List<string>();
        var text = _editor.Text;
        var matches = HeadingRegex().Matches(text);
        foreach (Match m in matches)
        {
            headings.Add(m.Groups[1].Value.Trim());
        }
        return headings;
    }

    private static string HeadingToAnchor(string heading)
    {
        return heading.ToLowerInvariant()
            .Replace(" ", "-")
            .Replace(".", "")
            .Replace(",", "")
            .Replace("!", "")
            .Replace("?", "");
    }

    [GeneratedRegex(@"^#{1,6}\s+(.+)$", RegexOptions.Multiline)]
    private static partial Regex HeadingRegex();
}
