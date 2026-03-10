using System.IO;

namespace MalpracticeMD.Models;

public class DocumentModel
{
    public string Content { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public bool IsModified { get; set; }

    public string FileName => FilePath != null ? Path.GetFileName(FilePath) : "Untitled";

    public string Title
    {
        get
        {
            var name = FileName;
            return IsModified ? $"*{name} - MalpracticeMD" : $"{name} - MalpracticeMD";
        }
    }
}
