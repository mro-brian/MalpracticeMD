using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using MalpracticeMD.Models;
using MalpracticeMD.Services;
using Microsoft.Win32;

namespace MalpracticeMD.ViewModels;

public enum ViewMode
{
    Split,
    EditorOnly,
    PreviewOnly
}

public class MainViewModel : ViewModelBase
{
    private readonly MarkdownService _markdownService = new();
    private readonly RecentFilesService _recentFilesService = new();
    private readonly DocumentModel _document = new();

    private string _markdownText = string.Empty;
    private string _htmlContent = string.Empty;
    private string _windowTitle = "Untitled - MalpracticeMD";
    private ViewMode _viewMode = ViewMode.Split;
    private int _line = 1;
    private int _column = 1;
    private int _wordCount;
    private int _charCount;
    private System.Windows.Threading.DispatcherTimer? _debounceTimer;

    private ThemePreference _themePreference;

    public MainViewModel()
    {
        NewCommand = new RelayCommand(NewDocument);
        OpenCommand = new RelayCommand(OpenDocument);
        SaveCommand = new RelayCommand(SaveDocument);
        SaveAsCommand = new RelayCommand(SaveDocumentAs);
        SplitViewCommand = new RelayCommand(() => ViewMode = ViewMode.Split);
        EditorOnlyCommand = new RelayCommand(() => ViewMode = ViewMode.EditorOnly);
        PreviewOnlyCommand = new RelayCommand(() => ViewMode = ViewMode.PreviewOnly);
        OpenRecentCommand = new RelayCommand(p => OpenFile(p as string ?? ""));
        RegisterFileAssociationCommand = new RelayCommand(RegisterFileAssociation);
        ThemeSystemCommand = new RelayCommand(() => ThemePreference = ThemePreference.System);
        ThemeLightCommand = new RelayCommand(() => ThemePreference = ThemePreference.Light);
        ThemeDarkCommand = new RelayCommand(() => ThemePreference = ThemePreference.Dark);

        _debounceTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(300)
        };
        _debounceTimer.Tick += (_, _) =>
        {
            _debounceTimer.Stop();
            UpdatePreview();
        };

        RefreshRecentFiles();
        UpdatePreview();
    }

    public ICommand NewCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand SaveAsCommand { get; }
    public ICommand SplitViewCommand { get; }
    public ICommand EditorOnlyCommand { get; }
    public ICommand PreviewOnlyCommand { get; }
    public ICommand OpenRecentCommand { get; }
    public ICommand RegisterFileAssociationCommand { get; }
    public ICommand ThemeSystemCommand { get; }
    public ICommand ThemeLightCommand { get; }
    public ICommand ThemeDarkCommand { get; }

    public event Action<ThemePreference>? ThemePreferenceChanged;

    public ThemePreference ThemePreference
    {
        get => _themePreference;
        set
        {
            if (SetProperty(ref _themePreference, value))
            {
                OnPropertyChanged(nameof(IsThemeSystem));
                OnPropertyChanged(nameof(IsThemeLight));
                OnPropertyChanged(nameof(IsThemeDark));
                ThemePreferenceChanged?.Invoke(value);
            }
        }
    }

    public bool IsThemeSystem => ThemePreference == ThemePreference.System;
    public bool IsThemeLight => ThemePreference == ThemePreference.Light;
    public bool IsThemeDark => ThemePreference == ThemePreference.Dark;

    public ObservableCollection<string> RecentFiles { get; } = new();

    public string MarkdownText
    {
        get => _markdownText;
        set
        {
            if (SetProperty(ref _markdownText, value))
            {
                _document.Content = value;
                _document.IsModified = true;
                WindowTitle = _document.Title;
                UpdateCounts();
                _debounceTimer?.Stop();
                _debounceTimer?.Start();
            }
        }
    }

    public string HtmlContent
    {
        get => _htmlContent;
        private set => SetProperty(ref _htmlContent, value);
    }

    public string WindowTitle
    {
        get => _windowTitle;
        private set => SetProperty(ref _windowTitle, value);
    }

    public ViewMode ViewMode
    {
        get => _viewMode;
        set
        {
            if (SetProperty(ref _viewMode, value))
            {
                OnPropertyChanged(nameof(IsEditorVisible));
                OnPropertyChanged(nameof(IsPreviewVisible));
                OnPropertyChanged(nameof(IsSplitView));
            }
        }
    }

    public bool IsEditorVisible => ViewMode != ViewMode.PreviewOnly;
    public bool IsPreviewVisible => ViewMode != ViewMode.EditorOnly;
    public bool IsSplitView => ViewMode == ViewMode.Split;

    public int Line
    {
        get => _line;
        set => SetProperty(ref _line, value);
    }

    public int Column
    {
        get => _column;
        set => SetProperty(ref _column, value);
    }

    public int WordCount
    {
        get => _wordCount;
        private set => SetProperty(ref _wordCount, value);
    }

    public int CharCount
    {
        get => _charCount;
        private set => SetProperty(ref _charCount, value);
    }

    public bool CanClose()
    {
        if (!_document.IsModified) return true;

        var result = MessageBox.Show(
            $"Do you want to save changes to {_document.FileName}?",
            "MalpracticeMD",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Warning);

        return result switch
        {
            MessageBoxResult.Yes => SaveAndReturn(),
            MessageBoxResult.No => true,
            _ => false
        };
    }

    public void OpenFile(string filePath)
    {
        if (!File.Exists(filePath)) return;
        if (!CanClose()) return;

        try
        {
            _markdownText = File.ReadAllText(filePath);
            _document.Content = _markdownText;
            _document.FilePath = filePath;
            _document.IsModified = false;
            WindowTitle = _document.Title;
            OnPropertyChanged(nameof(MarkdownText));
            UpdateCounts();
            UpdatePreview();
            _recentFilesService.AddFile(filePath);
            RefreshRecentFiles();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error opening file: {ex.Message}", "MalpracticeMD",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public void HandleDrop(string[] files)
    {
        var mdFile = files.FirstOrDefault(f =>
            f.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ||
            f.EndsWith(".markdown", StringComparison.OrdinalIgnoreCase));
        if (mdFile != null) OpenFile(mdFile);
    }

    private void NewDocument()
    {
        if (!CanClose()) return;

        _markdownText = string.Empty;
        _document.Content = string.Empty;
        _document.FilePath = null;
        _document.IsModified = false;
        WindowTitle = _document.Title;
        OnPropertyChanged(nameof(MarkdownText));
        UpdateCounts();
        UpdatePreview();
    }

    private void OpenDocument()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Markdown Files (*.md;*.markdown)|*.md;*.markdown|All Files (*.*)|*.*",
            DefaultExt = ".md"
        };

        if (dialog.ShowDialog() == true)
        {
            OpenFile(dialog.FileName);
        }
    }

    private void SaveDocument()
    {
        if (_document.FilePath != null)
            SaveToFile(_document.FilePath);
        else
            SaveDocumentAs();
    }

    private void SaveDocumentAs()
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Markdown Files (*.md)|*.md|All Files (*.*)|*.*",
            DefaultExt = ".md",
            FileName = _document.FileName
        };

        if (dialog.ShowDialog() == true)
        {
            SaveToFile(dialog.FileName);
        }
    }

    private void SaveToFile(string filePath)
    {
        try
        {
            File.WriteAllText(filePath, _markdownText);
            _document.FilePath = filePath;
            _document.IsModified = false;
            WindowTitle = _document.Title;
            _recentFilesService.AddFile(filePath);
            RefreshRecentFiles();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving file: {ex.Message}", "MalpracticeMD",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private bool SaveAndReturn()
    {
        SaveDocument();
        return !_document.IsModified;
    }

    private void UpdatePreview()
    {
        var html = _markdownService.ToHtml(_markdownText);
        HtmlContent = html;
    }

    private void UpdateCounts()
    {
        CharCount = _markdownText.Length;
        WordCount = string.IsNullOrWhiteSpace(_markdownText)
            ? 0
            : _markdownText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
    }

    private void RefreshRecentFiles()
    {
        RecentFiles.Clear();
        foreach (var f in _recentFilesService.RecentFiles)
            RecentFiles.Add(f);
    }

    private void RegisterFileAssociation()
    {
        FileAssociationService.Register();
        MessageBox.Show(
            "File association registered. You can now select MalpracticeMD in the 'Open With' menu for .md files.",
            "MalpracticeMD",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
}
