using Tesselware.UpdateRadar.Core.Models;

namespace Tesselware.UpdateRadar.Core.Demo;

public static class DemoCatalog
{
    public static IReadOnlyList<UpdateCandidate> Items { get; } =
    [
        new("Tesselware Notes", "Tesselware.Notes", "2.4.0", "2.4.2", "Tesselware", UpdateSeverity.Low, false, "Ускорен поиск по локальным заметкам."),
        new("PowerToys", "Microsoft.PowerToys", "0.95.1", "0.96.0", "winget", UpdateSeverity.Medium, true, "Обновлены FancyZones и Keyboard Manager."),
        new("Visual Studio Code", "Microsoft.VisualStudioCode", "1.104.3", "1.105.0", "winget", UpdateSeverity.Medium, false, "Исправлены ошибки редактора и расширений."),
        new("7-Zip", "7zip.7zip", "24.09", "25.01", "winget", UpdateSeverity.High, false, "Обновление включает исправления безопасности."),
        new("Terminal Preview", "Microsoft.WindowsTerminal.Preview", "1.22.2702", "1.23.1051", "msstore", UpdateSeverity.Low, false, "Новые настройки вкладок и небольшие исправления.")
    ];
}
