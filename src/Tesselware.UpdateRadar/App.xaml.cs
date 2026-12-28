using WpfApplication = System.Windows.Application;
using System.Windows;

namespace Tesselware.UpdateRadar;

public partial class App : WpfApplication
{
    public bool IsDarkTheme { get; private set; }

    public void ToggleTheme()
    {
        SetTheme(!IsDarkTheme);
    }

    public void SetTheme(bool isDark)
    {
        var dictionaries = Resources.MergedDictionaries;
        var currentTheme = dictionaries.FirstOrDefault(dictionary => dictionary.Source?.OriginalString.Contains("Theme.", StringComparison.OrdinalIgnoreCase) == true);
        if (currentTheme is not null)
        {
            dictionaries.Remove(currentTheme);
        }

        var themeName = isDark ? "Dark" : "Light";
        dictionaries.Insert(0, new ResourceDictionary
        {
            Source = new Uri($"Resources/Theme.{themeName}.xaml", UriKind.Relative)
        });
        IsDarkTheme = isDark;
    }

    public void SetLanguage(string locale)
    {
        var dictionaries = Resources.MergedDictionaries;
        var currentStrings = dictionaries.FirstOrDefault(dictionary => dictionary.Source?.OriginalString.Contains("Strings.", StringComparison.OrdinalIgnoreCase) == true);
        if (currentStrings is not null)
        {
            dictionaries.Remove(currentStrings);
        }

        var safeLocale = locale.Equals("en-US", StringComparison.OrdinalIgnoreCase) ? "en-US" : "ru-RU";
        dictionaries.Add(new ResourceDictionary
        {
            Source = new Uri($"Resources/Strings.{safeLocale}.xaml", UriKind.Relative)
        });
    }
}
