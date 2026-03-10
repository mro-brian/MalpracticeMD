using System.Text.RegularExpressions;
using System.Windows.Input;
using ICSharpCode.AvalonEdit;

namespace MalpracticeMD.Editor;

public partial class EditorBehavior
{
    private readonly TextEditor _editor;
    private readonly MarkdownCompletionProvider _completionProvider;

    private static readonly Dictionary<char, char> AutoClosePairs = new()
    {
        { '(', ')' },
        { '[', ']' },
        { '{', '}' },
        { '"', '"' },
    };

    public EditorBehavior(TextEditor editor)
    {
        _editor = editor;
        _completionProvider = new MarkdownCompletionProvider(editor);
    }

    public void HandleTextEntered(string text)
    {
        if (text.Length != 1) return;
        var ch = text[0];

        // Auto-close pairs
        if (AutoClosePairs.TryGetValue(ch, out var closing))
        {
            var offset = _editor.CaretOffset;
            _editor.Document.Insert(offset, closing.ToString());
            _editor.CaretOffset = offset;
        }

        // Auto-close bold/italic markers
        if (ch == '*' || ch == '_')
        {
            HandleEmphasisAutoClose(ch);
        }

        // Trigger completions
        if (ch == '[' || ch == '`' || ch == '|')
        {
            _completionProvider.ShowCompletions(text);
        }
        else if (ch == '#')
        {
            // Only show heading completions at line start
            var line = _editor.Document.GetLineByOffset(_editor.CaretOffset);
            var lineText = _editor.Document.GetText(line.Offset, _editor.CaretOffset - line.Offset);
            if (lineText.TrimStart() == "#")
                _completionProvider.ShowCompletions(text);
        }
        else if (ch == '-')
        {
            var line = _editor.Document.GetLineByOffset(_editor.CaretOffset);
            var lineText = _editor.Document.GetText(line.Offset, _editor.CaretOffset - line.Offset);
            if (lineText.TrimStart() == "-")
                _completionProvider.ShowCompletions(text);
        }
        else if (ch == '(')
        {
            // If preceded by ](, show heading completions for internal links
            var offset = _editor.CaretOffset;
            if (offset >= 2)
            {
                var preceding = _editor.Document.GetText(offset - 2, 1);
                if (preceding == "]")
                    _completionProvider.ShowHeadingCompletions();
            }
        }
    }

    public void HandleEnterKey(KeyEventArgs e)
    {
        var offset = _editor.CaretOffset;
        var line = _editor.Document.GetLineByOffset(offset);
        var lineText = _editor.Document.GetText(line.Offset, line.Length);

        // Auto-continue unordered lists
        var ulMatch = UnorderedListRegex().Match(lineText);
        if (ulMatch.Success)
        {
            var indent = ulMatch.Groups[1].Value;
            var marker = ulMatch.Groups[2].Value;
            var content = ulMatch.Groups[3].Value;

            if (string.IsNullOrWhiteSpace(content))
            {
                // Empty list item — remove it and stop the list
                e.Handled = true;
                _editor.Document.Replace(line.Offset, line.Length, "");
                _editor.Document.Insert(_editor.CaretOffset, "\n");
                _editor.CaretOffset = _editor.CaretOffset;
                return;
            }

            e.Handled = true;
            var insertion = $"\n{indent}{marker} ";
            _editor.Document.Insert(offset, insertion);
            _editor.CaretOffset = offset + insertion.Length;
            return;
        }

        // Auto-continue task lists
        var taskMatch = TaskListRegex().Match(lineText);
        if (taskMatch.Success)
        {
            var indent = taskMatch.Groups[1].Value;
            var marker = taskMatch.Groups[2].Value;
            var content = taskMatch.Groups[3].Value;

            if (string.IsNullOrWhiteSpace(content))
            {
                e.Handled = true;
                _editor.Document.Replace(line.Offset, line.Length, "");
                _editor.Document.Insert(_editor.CaretOffset, "\n");
                return;
            }

            e.Handled = true;
            var insertion = $"\n{indent}{marker} [ ] ";
            _editor.Document.Insert(offset, insertion);
            _editor.CaretOffset = offset + insertion.Length;
            return;
        }

        // Auto-continue ordered lists
        var olMatch = OrderedListRegex().Match(lineText);
        if (olMatch.Success)
        {
            var indent = olMatch.Groups[1].Value;
            var num = int.Parse(olMatch.Groups[2].Value);
            var content = olMatch.Groups[3].Value;

            if (string.IsNullOrWhiteSpace(content))
            {
                e.Handled = true;
                _editor.Document.Replace(line.Offset, line.Length, "");
                _editor.Document.Insert(_editor.CaretOffset, "\n");
                return;
            }

            e.Handled = true;
            var insertion = $"\n{indent}{num + 1}. ";
            _editor.Document.Insert(offset, insertion);
            _editor.CaretOffset = offset + insertion.Length;
            return;
        }

        // Auto-continue blockquotes
        var bqMatch = BlockQuoteRegex().Match(lineText);
        if (bqMatch.Success)
        {
            var prefix = bqMatch.Groups[1].Value;
            var content = bqMatch.Groups[2].Value;

            if (string.IsNullOrWhiteSpace(content))
            {
                e.Handled = true;
                _editor.Document.Replace(line.Offset, line.Length, "");
                _editor.Document.Insert(_editor.CaretOffset, "\n");
                return;
            }

            e.Handled = true;
            var insertion = $"\n{prefix}";
            _editor.Document.Insert(offset, insertion);
            _editor.CaretOffset = offset + insertion.Length;
            return;
        }
    }

    private void HandleEmphasisAutoClose(char ch)
    {
        var offset = _editor.CaretOffset;
        // Check if user just typed ** or __ (second character of a double marker)
        if (offset >= 2)
        {
            var prev = _editor.Document.GetCharAt(offset - 2);
            if (prev == ch)
            {
                // Typed ** or __, insert closing ** or __
                var closing = new string(ch, 2);
                _editor.Document.Insert(offset, closing);
                _editor.CaretOffset = offset;
            }
        }
    }

    [GeneratedRegex(@"^(\s*)([-*+])\s+(.*)$")]
    private static partial Regex UnorderedListRegex();

    [GeneratedRegex(@"^(\s*)([-*+])\s+\[[ xX]\]\s+(.*)$")]
    private static partial Regex TaskListRegex();

    [GeneratedRegex(@"^(\s*)(\d+)\.\s+(.*)$")]
    private static partial Regex OrderedListRegex();

    [GeneratedRegex(@"^((?:\s*>\s?)+)(.*)$")]
    private static partial Regex BlockQuoteRegex();
}
