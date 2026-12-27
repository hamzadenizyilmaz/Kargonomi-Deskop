using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using KargonomiDesktop.DTOs;
using Microsoft.Win32;

namespace KargonomiDesktop.Shell;

internal static class NativeTheme
{
    private const int UseImmersiveDarkMode = 20;

    public static bool IsDark(ThemeMode theme) => theme switch
    {
        ThemeMode.Dark => true,
        ThemeMode.Light => false,
        _ => Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0,
    };

    public static void Apply(Window window, bool dark)
    {
        var value = dark ? 1 : 0;
        // Eski Windows sürümlerinde yok.
        _ = DwmSetWindowAttribute(new WindowInteropHelper(window).EnsureHandle(), UseImmersiveDarkMode, ref value, sizeof(int));
        window.Resources["Surface"] = Brush(dark ? "#0F172A" : "#FFFFFF");
        window.Resources["Text"] = Brush(dark ? "#F1F5F9" : "#0F172A");
        window.Resources["Muted"] = Brush(dark ? "#94A3B8" : "#64748B");
        window.Resources["Line"] = Brush(dark ? "#334155" : "#CBD5E1");
        window.Resources["Field"] = Brush(dark ? "#1E293B" : "#FFFFFF");
        window.Resources["Danger"] = Brush(dark ? "#F87171" : "#B91C1C");
    }

    private static System.Windows.Media.SolidColorBrush Brush(string color)
    {
        var brush = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }

    [DllImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);
}
