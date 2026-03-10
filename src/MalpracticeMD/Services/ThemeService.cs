using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace MalpracticeMD.Services;

public enum AppTheme
{
    Light,
    Dark
}

public enum ThemePreference
{
    System,
    Light,
    Dark
}

public class ThemeService
{
    private readonly string _settingsPath;

    public event Action<AppTheme>? ThemeChanged;

    public AppTheme CurrentTheme { get; private set; }
    public ThemePreference Preference { get; private set; }

    public ThemeService()
    {
        var appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MalpracticeMD");
        Directory.CreateDirectory(appData);
        _settingsPath = Path.Combine(appData, "theme.json");

        Preference = LoadPreference();
        CurrentTheme = ResolveTheme(Preference);

        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category == UserPreferenceCategory.General && Preference == ThemePreference.System)
            {
                var newTheme = ResolveTheme(ThemePreference.System);
                if (newTheme != CurrentTheme)
                {
                    CurrentTheme = newTheme;
                    ThemeChanged?.Invoke(newTheme);
                }
            }
        };
    }

    public void SetPreference(ThemePreference preference)
    {
        Preference = preference;
        SavePreference(preference);
        var newTheme = ResolveTheme(preference);
        if (newTheme != CurrentTheme)
        {
            CurrentTheme = newTheme;
            ThemeChanged?.Invoke(newTheme);
        }
    }

    private static AppTheme ResolveTheme(ThemePreference preference)
    {
        return preference switch
        {
            ThemePreference.Light => AppTheme.Light,
            ThemePreference.Dark => AppTheme.Dark,
            _ => DetectSystemTheme()
        };
    }

    private static AppTheme DetectSystemTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var value = key?.GetValue("AppsUseLightTheme");
            if (value is int intVal)
                return intVal == 0 ? AppTheme.Dark : AppTheme.Light;
        }
        catch { }
        return AppTheme.Light;
    }

    private ThemePreference LoadPreference()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var json = File.ReadAllText(_settingsPath);
                var pref = JsonSerializer.Deserialize<string>(json);
                if (Enum.TryParse<ThemePreference>(pref, out var result))
                    return result;
            }
        }
        catch { }
        return ThemePreference.System;
    }

    private void SavePreference(ThemePreference preference)
    {
        try
        {
            var json = JsonSerializer.Serialize(preference.ToString());
            File.WriteAllText(_settingsPath, json);
        }
        catch { }
    }

    public static ResourceDictionary GetThemeResources(AppTheme theme)
    {
        var dict = new ResourceDictionary();

        if (theme == AppTheme.Dark)
        {
            dict["WindowBackground"] = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E));
            dict["PanelBackground"] = new SolidColorBrush(Color.FromRgb(0x25, 0x25, 0x25));
            dict["ToolbarBackground"] = new SolidColorBrush(Color.FromRgb(0x2D, 0x2D, 0x2D));
            dict["StatusBarBackground"] = new SolidColorBrush(Color.FromRgb(0x00, 0x7A, 0xCC));
            dict["MenuBackground"] = new SolidColorBrush(Color.FromRgb(0x2D, 0x2D, 0x2D));
            dict["SplitterBackground"] = new SolidColorBrush(Color.FromRgb(0x3E, 0x3E, 0x3E));
            dict["ForegroundBrush"] = new SolidColorBrush(Color.FromRgb(0xD4, 0xD4, 0xD4));
            dict["SecondaryForeground"] = new SolidColorBrush(Color.FromRgb(0x9D, 0x9D, 0x9D));
            dict["StatusBarForeground"] = new SolidColorBrush(Colors.White);
            dict["EditorBackground"] = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E));
            dict["EditorForeground"] = new SolidColorBrush(Color.FromRgb(0xD4, 0xD4, 0xD4));
            dict["LineNumbersForeground"] = new SolidColorBrush(Color.FromRgb(0x85, 0x85, 0x85));
            dict["BorderBrush"] = new SolidColorBrush(Color.FromRgb(0x3E, 0x3E, 0x3E));
        }
        else
        {
            dict["WindowBackground"] = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
            dict["PanelBackground"] = new SolidColorBrush(Colors.White);
            dict["ToolbarBackground"] = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
            dict["StatusBarBackground"] = new SolidColorBrush(Color.FromRgb(0x00, 0x7A, 0xCC));
            dict["MenuBackground"] = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
            dict["SplitterBackground"] = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0));
            dict["ForegroundBrush"] = new SolidColorBrush(Color.FromRgb(0x1F, 0x23, 0x28));
            dict["SecondaryForeground"] = new SolidColorBrush(Color.FromRgb(0x65, 0x6D, 0x76));
            dict["StatusBarForeground"] = new SolidColorBrush(Colors.White);
            dict["EditorBackground"] = new SolidColorBrush(Colors.White);
            dict["EditorForeground"] = new SolidColorBrush(Color.FromRgb(0x1F, 0x23, 0x28));
            dict["LineNumbersForeground"] = new SolidColorBrush(Color.FromRgb(0xAA, 0xAA, 0xAA));
            dict["BorderBrush"] = new SolidColorBrush(Color.FromRgb(0xD0, 0xD7, 0xDE));
        }

        return dict;
    }
}
