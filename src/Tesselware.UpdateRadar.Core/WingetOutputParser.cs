using Tesselware.UpdateRadar.Core.Models;

namespace Tesselware.UpdateRadar.Core.Parsing;

public static class WingetOutputParser
{
    public static IReadOnlyList<UpdateCandidate> Parse(string output)
    {
        ArgumentNullException.ThrowIfNull(output);

        var updates = new List<UpdateCandidate>();
        foreach (var rawLine in output.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.TrimEnd();
            if (line.Length == 0 || line.StartsWith("---", StringComparison.Ordinal) || line.Contains("Имя", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var columns = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (columns.Length < 5)
            {
                continue;
            }

            var name = string.Join(' ', columns.Take(columns.Length - 4));
            if (name.Contains("Доступны обновления", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            updates.Add(new UpdateCandidate(
                name,
                columns[^4],
                columns[^3],
                columns[^2],
                columns[^1],
                UpdateSeverity.Medium,
                RequiresRestart: false,
                Notes: "Данные получены из WinGet."));
        }

        return updates;
    }
}
