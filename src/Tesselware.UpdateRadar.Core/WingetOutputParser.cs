using Tesselware.UpdateRadar.Core.Models;
using System.Text.RegularExpressions;

namespace Tesselware.UpdateRadar.Core.Parsing;

public static partial class WingetOutputParser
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

            var match = RowRegex().Match(line);
            if (!match.Success)
            {
                continue;
            }

            var name = match.Groups["name"].Value.Trim();
            if (name.Contains("Доступны обновления", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            updates.Add(new UpdateCandidate(
                name,
                match.Groups["id"].Value,
                match.Groups["installed"].Value,
                match.Groups["available"].Value,
                match.Groups["source"].Value,
                UpdateSeverity.Medium,
                RequiresRestart: false,
                Notes: "Данные получены из WinGet."));
        }

        return updates;
    }

    [GeneratedRegex("^\\s*(?<name>.+?)\\s{2,}(?<id>\\S+)\\s+(?<installed>\\S+)\\s+(?<available>\\S+)\\s+(?<source>\\S+)\\s*$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex RowRegex();
}
