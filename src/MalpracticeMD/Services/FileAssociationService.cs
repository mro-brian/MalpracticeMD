using Microsoft.Win32;

namespace MalpracticeMD.Services;

public static class FileAssociationService
{
    private const string ProgId = "MalpracticeMD.md";
    private const string FileExtension = ".md";

    public static void Register()
    {
        try
        {
            var exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath)) return;

            // Register ProgId
            using var progKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProgId}");
            progKey?.SetValue("", "Markdown Document");

            using var iconKey = progKey?.CreateSubKey("DefaultIcon");
            iconKey?.SetValue("", $"\"{exePath}\",0");

            using var commandKey = progKey?.CreateSubKey(@"shell\open\command");
            commandKey?.SetValue("", $"\"{exePath}\" \"%1\"");

            // Register extension association under OpenWithProgids
            using var extKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{FileExtension}\OpenWithProgids");
            extKey?.SetValue(ProgId, new byte[0], RegistryValueKind.None);

            // Notify shell of changes
            NativeMethods.SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
        }
        catch
        {
            // Non-critical — silently fail if registry access is denied
        }
    }

    public static bool IsRegistered()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{ProgId}");
            return key != null;
        }
        catch
        {
            return false;
        }
    }
}

internal static class NativeMethods
{
    [System.Runtime.InteropServices.DllImport("shell32.dll")]
    internal static extern void SHChangeNotify(int wEventId, int uFlags, IntPtr dwItem1, IntPtr dwItem2);
}
