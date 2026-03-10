# MalpracticeMD

A lightweight Windows desktop markdown editor with live preview. The name is the joke — the app itself is professional and polished.

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4) ![WPF](https://img.shields.io/badge/WPF-Windows-0078D6) ![License](https://img.shields.io/badge/license-MIT-green)

## Features

- **Live Preview** — Side-by-side editor and rendered preview with real-time updates (300ms debounce)
- **GitHub-Flavored Markdown** — Tables, task lists, fenced code blocks, strikethrough, emoji, auto-links (via Markdig)
- **Syntax Highlighting** — Full markdown highlighting with light and dark themes
- **Smart Editing** — Auto-close pairs, auto-continue lists/blockquotes, heading completion, link reference completion
- **View Modes** — Split view, editor-only, or preview-only
- **Theming** — Follows Windows system theme or manual Light/Dark override
- **File Association** — Registers as a `.md` handler so you can right-click → Open With
- **Single EXE** — Publishes as one self-contained executable with zero prerequisites
- **Recent Files** — Quick access to your last 10 documents
- **Status Bar** — Line/column, word count, character count, encoding

## Tech Stack

| Component | Library |
|-----------|---------|
| UI Framework | WPF (.NET 8, C# 12) |
| Code Editor | [AvalonEdit](https://github.com/icsharpcode/AvalonEdit) 6.3 |
| Markdown Engine | [Markdig](https://github.com/xoofx/markdig) 0.37 |
| Preview Renderer | [WebView2](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) |

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows 10 or later

### Build & Run

```bash
# Clone the repo
git clone https://github.com/mro-brian/MalpracticeMD.git
cd MalpracticeMD

# Run in development
dotnet run --project src/MalpracticeMD

# Or build a release
dotnet build src/MalpracticeMD -c Release
```

### Publish as Single EXE

```bash
dotnet publish src/MalpracticeMD -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

The output will be at `src/MalpracticeMD/bin/Release/net8.0-windows/win-x64/publish/MalpracticeMD.exe`. Distribute this single file — no installation needed.

### Open a File

```bash
# Launch with a file
MalpracticeMD.exe "C:\path\to\notes.md"

# Or just drag and drop a .md file onto the window
```

## Keyboard Shortcuts

| Shortcut | Action |
|----------|--------|
| Ctrl+N | New file |
| Ctrl+O | Open file |
| Ctrl+S | Save |
| Ctrl+Shift+S | Save As |
| Ctrl+Z | Undo |
| Ctrl+Y | Redo |
| Ctrl+F | Find |
| Ctrl+H | Find & Replace |

## Project Structure

```
src/MalpracticeMD/
├── App.xaml.cs                 # Entry point, startup logic
├── MainWindow.xaml/.cs         # Main UI, theme application
├── Models/                     # Document data model
├── ViewModels/                 # MVVM view models and commands
├── Views/                      # Value converters
├── Editor/                     # Editor behavior, autocomplete
├── Services/                   # Markdown, theme, file association, recent files
├── Resources/                  # CSS styling, syntax highlighting definitions
└── Assets/                     # Application icon
```

## Architecture

The app follows the **MVVM pattern**:

- **Model** — `DocumentModel` tracks content, file path, and modification state
- **ViewModel** — `MainViewModel` exposes commands and bindable properties
- **View** — WPF XAML with data binding to the view model
- **Services** — `MarkdownService`, `ThemeService`, `FileAssociationService`, `RecentFilesService`

## Configuration

User preferences are stored in `%LocalAppData%\MalpracticeMD\`:

| File | Purpose |
|------|---------|
| `theme.json` | Theme preference (System, Light, or Dark) |
| `recent.json` | Recently opened files (up to 10) |
