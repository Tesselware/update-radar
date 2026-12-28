using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Tesselware.UpdateRadar.Core.Models;

namespace Tesselware.UpdateRadar.Core.Services;

public sealed class WingetUpdateInstaller : IUpdateInstaller
{
    private static readonly Regex PercentRegex = new(@"(?<percent>\d{1,3})%", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public async Task<InstallResult> InstallAsync(
        UpdateCandidate update,
        IProgress<InstallProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        if (!OperatingSystem.IsWindows())
        {
            return new InstallResult(false, -1, string.Empty, "Установка через WinGet доступна только в Windows.");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = "winget.exe",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        startInfo.ArgumentList.Add("upgrade");
        startInfo.ArgumentList.Add("--id");
        startInfo.ArgumentList.Add(update.Id);
        startInfo.ArgumentList.Add("--exact");
        startInfo.ArgumentList.Add("--include-unknown");
        startInfo.ArgumentList.Add("--accept-source-agreements");
        startInfo.ArgumentList.Add("--accept-package-agreements");
        startInfo.ArgumentList.Add("--disable-interactivity");

        using var process = new Process { StartInfo = startInfo };
        var output = new StringBuilder();
        try
        {
            if (!process.Start())
            {
                return new InstallResult(false, -1, string.Empty, "Не удалось запустить WinGet.");
            }

            progress?.Report(new InstallProgress(1, "Запускаем установщик"));
            var stdoutTask = ReadLinesAsync(process.StandardOutput, output, progress, cancellationToken);
            var stderrTask = ReadLinesAsync(process.StandardError, output, progress, cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            await Task.WhenAll(stdoutTask, stderrTask);

            var text = output.ToString();
            return process.ExitCode == 0
                ? new InstallResult(true, process.ExitCode, text)
                : new InstallResult(false, process.ExitCode, text, $"WinGet завершился с кодом {process.ExitCode}.");
        }
        catch (OperationCanceledException)
        {
            TryKill(process);
            throw;
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            TryKill(process);
            return new InstallResult(false, -1, output.ToString(), $"WinGet недоступен. {exception.Message}");
        }
    }

    private static async Task ReadLinesAsync(
        StreamReader reader,
        StringBuilder output,
        IProgress<InstallProgress>? progress,
        CancellationToken cancellationToken)
    {
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            output.AppendLine(line);
            var match = PercentRegex.Match(line);
            var percent = match.Success && int.TryParse(match.Groups["percent"].Value, out var value)
                ? Math.Clamp(value, 1, 99)
                : 0;
            progress?.Report(new InstallProgress(percent, line, line));
        }
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch
        {
            // Best-effort cleanup after cancellation.
        }
    }
}
