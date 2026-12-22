using System.Windows;
using System.Windows.Media;
using InputSoftware.Core;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace InputSoftware.App;

public static class ThemeService
{
    public const string DefaultAccentHex = "#FF6A3D";
    private static readonly AppSettingsStore SettingsStore = new();

    public static void Initialize()
    {
        var settings = SettingsStore.Load();
        SetAccentColor(settings.AccentColorHex ?? DefaultAccentHex, persist: false);
    }

    public static bool TrySetAccentColor(string hex, bool persist = true)
    {
        try
        {
            SetAccentColor(hex, persist);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void SetAccentColor(string hex, bool persist)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        var hover = Lighten(color, 0.18);

        SetBrush("Accent", color);
        SetBrush("AccentHover", hover);
        SetBrush("AccentText", ReadableTextColor(color));

        if (persist)
        {
            var settings = SettingsStore.Load();
            settings.AccentColorHex = hex;
            SettingsStore.Save(settings);
        }
    }

    private static void SetBrush(string key, Color color)
        => Application.Current.Resources[key] = new SolidColorBrush(color);

    private static Color Lighten(Color c, double amount)
    {
        byte Adjust(byte component) => (byte)Math.Min(255, component + (255 - component) * amount);
        return Color.FromRgb(Adjust(c.R), Adjust(c.G), Adjust(c.B));
    }

    /// <summary>Picks black or white text depending on how light/dark the given color is.</summary>
    private static Color ReadableTextColor(Color c)
    {
        var luminance = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
        return luminance > 0.6 ? Colors.Black : Colors.White;
    }
}
