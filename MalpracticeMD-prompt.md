# MalpracticeMD — Project Prompt

## Overview

Build a Windows desktop markdown viewer and editor called **MalpracticeMD**. It should be a clean, modern, and lightweight application for editing `.md` files with a live preview. The name is the joke — the app itself should have a professional, polished UI.

## Tech Stack

- **Framework:** WPF (.NET 8+, C#)
- **Markdown rendering:** Use a WebView2 control to render markdown as HTML in the preview pane. Use the Markdig library for markdown-to-HTML conversion.
- **Deployment:** Must support publishing as a single self-contained `.exe` (`dotnet publish -r win-x64 --self-contained -p:PublishSingleFile=true`) so it can be shared with other Windows users with zero prerequisites or installation.

## Core Features (MVP)

### File Operations
- Create new markdown files
- Open existing `.md` files via file dialog or drag-and-drop
- **Open With / command-line argument support:** The app must accept a file path as a command-line argument (e.g., `MalpracticeMD.exe "C:\path\to\file.md"`) so it works correctly when launched from the Windows "Open With" dialog or right-click context menu. If a file path is passed on launch, open it immediately. If no argument is passed, start with a new empty document.
- Save and Save As
- Track unsaved changes (show indicator in title bar, prompt before closing)
- Recent files list
- Register `.md` file association on first run or via a settings option, so users can set MalpracticeMD as their default markdown editor through Windows "Open With" → "Choose another app"

### Editor Pane
- Use a rich code editing control (e.g., AvalonEdit) rather than a plain TextBox. This is critical for the syntax highlighting and auto-completion features below.
- Monospace font
- Line numbers
- **Full syntax highlighting** for all markdown elements: headings (all levels), bold, italic, bold-italic, strikethrough, inline code, fenced code blocks (with language-aware highlighting inside code fences where possible), block quotes, links, images, HTML tags, horizontal rules, tables, task list checkboxes, and footnotes. Use distinct, visually clear colors/styles for each element.
- **Auto-completion:** Provide intelligent completions as the user types, including:
  - Markdown syntax completion (e.g., auto-close `**` for bold, `` ` `` for code, `[]()` for links, `![]()` for images)
  - Auto-complete link references and image paths from the current document
  - Auto-complete heading references for internal links (e.g., `[](#heading-name)`)
  - Auto-indent list items and blockquotes on Enter
  - Auto-continue lists (numbered and bulleted) when pressing Enter on a list item
- Standard keyboard shortcuts (Ctrl+S save, Ctrl+O open, Ctrl+N new, Ctrl+Z/Y undo/redo)
- Find and replace (Ctrl+F / Ctrl+H)

### Preview Pane
- Live-rendered HTML preview of the markdown content using WebView2
- Updates as the user types (with a short debounce to avoid lag)
- Styled with a clean, readable CSS theme (similar to GitHub-flavored markdown)
- Support for GFM features: tables, task lists, fenced code blocks, strikethrough

### Layout
- **Default:** Split pane with editor on the left and preview on the right
- **Toggle modes:** Toolbar buttons or keyboard shortcuts to switch between:
  - Split view (side-by-side)
  - Editor only (full width)
  - Preview only (full width)
- Resizable split pane divider

## UI / Design

- Clean, minimal, modern Windows look — no gimmicks or theming beyond the app name
- Dark and light mode support (ideally follows the Windows system theme)
- Toolbar with icon buttons for common actions (new, open, save, undo, redo, view mode toggles)
- Status bar showing: line/column number, word count, character count, encoding

## Future Roadmap (Do Not Build Yet)

These features are planned for future iterations. Do not implement them now, but keep the architecture flexible enough to support them later:

- Tabbed editing (multiple open files)
- File explorer / folder tree sidebar
- Export to HTML and PDF
- Custom CSS themes for the preview pane
- Markdown toolbar (insert bold, italic, link, image, table via buttons)
- Spell checking
- Markdown linting / diagnostics
- Scroll sync between editor and preview
- Image paste support (paste from clipboard, save to relative path)
- Plugin / extension system

## Project Structure

Organize the solution cleanly:

```
MalpracticeMD/
├── MalpracticeMD.sln
└── src/
    └── MalpracticeMD/
        ├── MalpracticeMD.csproj
        ├── App.xaml / App.xaml.cs
        ├── MainWindow.xaml / MainWindow.xaml.cs
        ├── Models/
        ├── ViewModels/
        ├── Views/
        ├── Services/
        ├── Resources/
        │   └── preview.css
        └── Assets/
            └── app-icon.ico
```

Use MVVM where practical, but don't over-architect for the MVP. Keep it simple and working.
