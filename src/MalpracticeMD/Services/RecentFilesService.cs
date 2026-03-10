using System.IO;
using System.Text.Json;

namespace MalpracticeMD.Services;

public class RecentFilesService
{
    private const int MaxRecentFiles = 10;
    private readonly string _filePath;
    private List<string> _recentFiles = new();

    public RecentFilesService()
    {
        var appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MalpracticeMD");
        Directory.CreateDirectory(appData);
        _filePath = Path.Combine(appData, "recent.json");
        Load();
    }

    public IReadOnlyList<string> RecentFiles => _recentFiles.AsReadOnly();

    public void AddFile(string filePath)
    {
        var normalized = Path.GetFullPath(filePath);
        _recentFiles.Remove(normalized);
        _recentFiles.Insert(0, normalized);
        if (_recentFiles.Count > MaxRecentFiles)
            _recentFiles.RemoveRange(MaxRecentFiles, _recentFiles.Count - MaxRecentFiles);
        Save();
    }

    private void Load()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                var json = File.ReadAllText(_filePath);
                _recentFiles = JsonSerializer.Deserialize<List<string>>(json) ?? new();
            }
        }
        catch
        {
            _recentFiles = new();
        }
    }

    private void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(_recentFiles);
            File.WriteAllText(_filePath, json);
        }
        catch
        {
            // Silently fail on save errors
        }
    }
}
