using System.Windows.Media;
using ICSharpCode.AvalonEdit.CodeCompletion;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Editing;

namespace MalpracticeMD.Editor;

public class MarkdownCompletionData : ICompletionData
{
    public MarkdownCompletionData(string text, string description, string insertionText, int caretOffset = 0)
    {
        Text = text;
        Description = description;
        InsertionText = insertionText;
        CaretOffset = caretOffset;
    }

    public string Text { get; }
    public object Description { get; }
    public object Content => Text;
    public ImageSource? Image => null;
    public double Priority => 0;
    public string InsertionText { get; }
    public int CaretOffset { get; }

    public void Complete(TextArea textArea, ISegment completionSegment, EventArgs insertionRequestEventArgs)
    {
        textArea.Document.Replace(completionSegment, InsertionText);
        if (CaretOffset != 0)
        {
            textArea.Caret.Offset += CaretOffset;
        }
    }
}
