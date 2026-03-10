using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml;
using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Highlighting.Xshd;
using MalpracticeMD.Editor;
using MalpracticeMD.Services;
using MalpracticeMD.ViewModels;

namespace MalpracticeMD;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly ThemeService _themeService;
    private EditorBehavior? _editorBehavior;
    private string _previewCss = string.Empty;
    private IHighlightingDefinition? _lightHighlighting;
    private IHighlightingDefinition? _darkHighlighting;

    public MainWindow()
    {
        _themeService = new ThemeService();

        // Apply theme resources before InitializeComponent so DynamicResources resolve
        ApplyTheme(_themeService.CurrentTheme);

        InitializeComponent();

        _viewModel = new MainViewModel();
        _viewModel.ThemePreference = _themeService.Preference;
        DataContext = _viewModel;

        LoadSyntaxHighlighting();
        LoadPreviewCss();
        SetupEditor();
        SetupPreview();

        _viewModel.PropertyChanged += ViewModel_PropertyChanged;

        // ViewModel tells us the user picked a theme from the menu
        _viewModel.ThemePreferenceChanged += pref =>
        {
            _themeService.SetPreference(pref);
        };

        // ThemeService tells us the resolved theme changed (from user choice or system change)
        _themeService.ThemeChanged += theme =>
        {
            Dispatcher.Invoke(() => ApplyTheme(theme));
        };
    }

    public void OpenFileFromArgs(string filePath)
    {
        _viewModel.OpenFile(filePath);
    }

    private void ApplyTheme(AppTheme theme)
    {
        // Merge theme resources into application resources
        var themeDict = ThemeService.GetThemeResources(theme);
        var appResources = Application.Current.Resources;

        foreach (var key in themeDict.Keys)
        {
            appResources[key] = themeDict[key];
        }

        // Override WPF system colors so menus, toolbars, and popups respect our theme.
        // This is the most reliable way to theme WPF chrome controls.
        if (theme == AppTheme.Dark)
        {
            var darkBg = Color.FromRgb(0x2D, 0x2D, 0x2D);
            var darkFg = Color.FromRgb(0xD4, 0xD4, 0xD4);
            var darkBorder = Color.FromRgb(0x3E, 0x3E, 0x3E);
            var darkHighlight = Color.FromRgb(0x3E, 0x3E, 0x3E);
            var darkHighlightText = Colors.White;

            appResources[SystemColors.MenuColorKey] = darkBg;
            appResources[SystemColors.MenuTextColorKey] = darkFg;
            appResources[SystemColors.MenuBarColorKey] = darkBg;
            appResources[SystemColors.MenuHighlightColorKey] = darkHighlight;
            appResources[SystemColors.WindowColorKey] = Color.FromRgb(0x1E, 0x1E, 0x1E);
            appResources[SystemColors.WindowTextColorKey] = darkFg;
            appResources[SystemColors.ControlColorKey] = darkBg;
            appResources[SystemColors.ControlTextColorKey] = darkFg;
            appResources[SystemColors.GrayTextColorKey] = Color.FromRgb(0x9D, 0x9D, 0x9D);
            appResources[SystemColors.HighlightColorKey] = darkHighlight;
            appResources[SystemColors.HighlightTextColorKey] = darkHighlightText;
            appResources[SystemColors.InactiveSelectionHighlightBrushKey] = new SolidColorBrush(darkHighlight);

            appResources[SystemColors.MenuBrushKey] = new SolidColorBrush(darkBg);
            appResources[SystemColors.MenuTextBrushKey] = new SolidColorBrush(darkFg);
            appResources[SystemColors.MenuBarBrushKey] = new SolidColorBrush(darkBg);
            appResources[SystemColors.WindowBrushKey] = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E));
            appResources[SystemColors.WindowTextBrushKey] = new SolidColorBrush(darkFg);
            appResources[SystemColors.ControlBrushKey] = new SolidColorBrush(darkBg);
            appResources[SystemColors.ControlTextBrushKey] = new SolidColorBrush(darkFg);
            appResources[SystemColors.GrayTextBrushKey] = new SolidColorBrush(Color.FromRgb(0x9D, 0x9D, 0x9D));
            appResources[SystemColors.HighlightBrushKey] = new SolidColorBrush(darkHighlight);
            appResources[SystemColors.HighlightTextBrushKey] = new SolidColorBrush(darkHighlightText);
        }
        else
        {
            // Remove overrides to restore system defaults
            var systemColorKeys = new object[]
            {
                SystemColors.MenuColorKey, SystemColors.MenuTextColorKey,
                SystemColors.MenuBarColorKey, SystemColors.MenuHighlightColorKey,
                SystemColors.WindowColorKey, SystemColors.WindowTextColorKey,
                SystemColors.ControlColorKey, SystemColors.ControlTextColorKey,
                SystemColors.GrayTextColorKey, SystemColors.HighlightColorKey,
                SystemColors.HighlightTextColorKey, SystemColors.InactiveSelectionHighlightBrushKey,
                SystemColors.MenuBrushKey, SystemColors.MenuTextBrushKey,
                SystemColors.MenuBarBrushKey, SystemColors.WindowBrushKey,
                SystemColors.WindowTextBrushKey, SystemColors.ControlBrushKey,
                SystemColors.ControlTextBrushKey, SystemColors.GrayTextBrushKey,
                SystemColors.HighlightBrushKey, SystemColors.HighlightTextBrushKey,
            };
            foreach (var key in systemColorKeys)
            {
                appResources.Remove(key);
            }
        }

        // Update editor colors
        if (Editor != null)
        {
            var editorBg = appResources["EditorBackground"] as SolidColorBrush;
            var editorFg = appResources["EditorForeground"] as SolidColorBrush;
            var lineNumFg = appResources["LineNumbersForeground"] as SolidColorBrush;

            if (editorBg != null) Editor.Background = editorBg;
            if (editorFg != null) Editor.Foreground = editorFg;
            if (lineNumFg != null) Editor.LineNumbersForeground = lineNumFg;

            // Swap syntax highlighting
            Editor.SyntaxHighlighting = theme == AppTheme.Dark ? _darkHighlighting : _lightHighlighting;
        }

        // Force WebView2 to re-render with correct theme
        if (_viewModel != null)
        {
            UpdatePreviewContent(_viewModel.HtmlContent);
        }
    }

    private void LoadSyntaxHighlighting()
    {
        _lightHighlighting = LoadHighlightingFromResource("pack://application:,,,/Resources/MarkdownSyntax.xshd");
        _darkHighlighting = LoadHighlightingFromResource("pack://application:,,,/Resources/MarkdownSyntaxDark.xshd");

        Editor.SyntaxHighlighting = _themeService.CurrentTheme == AppTheme.Dark
            ? _darkHighlighting
            : _lightHighlighting;
    }

    private static IHighlightingDefinition? LoadHighlightingFromResource(string resourceUri)
    {
        try
        {
            using var stream = Application.GetResourceStream(new Uri(resourceUri))?.Stream;
            if (stream != null)
            {
                using var reader = new XmlTextReader(stream);
                return HighlightingLoader.Load(reader, HighlightingManager.Instance);
            }
        }
        catch { }
        return null;
    }

    private void LoadPreviewCss()
    {
        try
        {
            using var stream = Application.GetResourceStream(
                new Uri("pack://application:,,,/Resources/preview.css"))?.Stream;
            if (stream != null)
            {
                using var reader = new StreamReader(stream);
                _previewCss = reader.ReadToEnd();
            }
        }
        catch
        {
            _previewCss = "body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif; padding: 20px; max-width: 900px; margin: 0 auto; }";
        }
    }

    private void SetupEditor()
    {
        _editorBehavior = new EditorBehavior(Editor);

        Editor.TextArea.TextEntered += (_, e) =>
        {
            if (e.Text != null)
                _editorBehavior.HandleTextEntered(e.Text);
        };

        Editor.TextChanged += (_, _) =>
        {
            _viewModel.MarkdownText = Editor.Text;
        };

        Editor.TextArea.Caret.PositionChanged += (_, _) =>
        {
            _viewModel.Line = Editor.TextArea.Caret.Line;
            _viewModel.Column = Editor.TextArea.Caret.Column;
        };

        Editor.TextArea.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
            {
                _editorBehavior.HandleEnterKey(e);
            }
        };

        // Install search panel once
        ICSharpCode.AvalonEdit.Search.SearchPanel.Install(Editor);
    }

    private async void SetupPreview()
    {
        try
        {
            await Preview.EnsureCoreWebView2Async(null);

            // Set WebView2 background to match theme
            var bgColor = _themeService.CurrentTheme == AppTheme.Dark
                ? System.Drawing.Color.FromArgb(0x0D, 0x11, 0x17)
                : System.Drawing.Color.White;
            Preview.DefaultBackgroundColor = bgColor;

            UpdatePreviewContent(_viewModel.HtmlContent);
        }
        catch
        {
            // WebView2 runtime not available
        }
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.HtmlContent))
        {
            UpdatePreviewContent(_viewModel.HtmlContent);
        }
        else if (e.PropertyName == nameof(MainViewModel.MarkdownText))
        {
            if (Editor.Text != _viewModel.MarkdownText)
            {
                Editor.Text = _viewModel.MarkdownText;
            }
        }
        else if (e.PropertyName == nameof(MainViewModel.ViewMode))
        {
            UpdateColumnWidths();
        }
    }

    private void UpdatePreviewContent(string htmlBody)
    {
        if (Preview.CoreWebView2 == null) return;

        // Directly inject the correct CSS variable values based on app theme
        // instead of relying on prefers-color-scheme which WebView2 doesn't honor
        var darkOverride = _themeService.CurrentTheme == AppTheme.Dark
            ? @":root {
                --color-fg: #e6edf3;
                --color-bg: #0d1117;
                --color-border: #30363d;
                --color-link: #58a6ff;
                --color-code-bg: #161b22;
                --color-blockquote-fg: #8b949e;
                --color-blockquote-border: #30363d;
                --color-hr: #21262d;
            }"
            : "";

        var fullHtml = $@"<!DOCTYPE html>
<html>
<head>
<meta charset=""utf-8"">
<style>{_previewCss}</style>
<style>{darkOverride}</style>
</head>
<body>
{htmlBody}
</body>
</html>";

        Preview.DefaultBackgroundColor = _themeService.CurrentTheme == AppTheme.Dark
            ? System.Drawing.Color.FromArgb(0x0D, 0x11, 0x17)
            : System.Drawing.Color.White;

        Preview.NavigateToString(fullHtml);
    }

    private void UpdateColumnWidths()
    {
        switch (_viewModel.ViewMode)
        {
            case ViewMode.Split:
                EditorColumn.Width = new GridLength(1, GridUnitType.Star);
                SplitterColumn.Width = GridLength.Auto;
                PreviewColumn.Width = new GridLength(1, GridUnitType.Star);
                break;
            case ViewMode.EditorOnly:
                EditorColumn.Width = new GridLength(1, GridUnitType.Star);
                SplitterColumn.Width = new GridLength(0);
                PreviewColumn.Width = new GridLength(0);
                break;
            case ViewMode.PreviewOnly:
                EditorColumn.Width = new GridLength(0);
                SplitterColumn.Width = new GridLength(0);
                PreviewColumn.Width = new GridLength(1, GridUnitType.Star);
                break;
        }
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            _viewModel.HandleDrop(files);
        }
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_Closing(object sender, CancelEventArgs e)
    {
        if (!_viewModel.CanClose())
        {
            e.Cancel = true;
        }
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
