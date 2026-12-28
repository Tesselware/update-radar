using System.Diagnostics;
using System.Text;
using Tesselware.UpdateRadar.Core.Models;
using Tesselware.UpdateRadar.Core.Parsing;

namespace Tesselware.UpdateRadar.Core.Services;

public sealed class WingetUpdateScanner : IUpdateScanner
{
    public async Task<ScanResult> ScanAsync(CancellationToken cancellationToken = default)
    {
        var startedAt = DateTimeOffset.UtcNow;
        var stopwatch = Stopwatch.StartNew();

        if (!OperatingSystem.IsWindows())
        {
            return ScanResult.Failed(startedAt, stopwatch.Elapsed, "WinGet доступен только в Windows.");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = "winget.exe",
            Arguments = "upgrade --include-unknown --disable-interactivity",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        Process? process = null;
        try
        {
            process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
            if (!process.Start())
            {
                return ScanResult.Failed(startedAt, stopwatch.Elapsed, "Не удалось запустить WinGet.");
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));
            var outputTask = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var errorTask = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);

            var output = await outputTask;
            var error = await errorTask;
            var updates = WingetOutputParser.Parse(output);

            stopwatch.Stop();
            if (process.ExitCode != 0 && updates.Count == 0)
            {
                var message = string.IsNullOrWhiteSpace(error)
                    ? $"WinGet завершился с кодом {process.ExitCode}."
                    : error.Trim();
                return ScanResult.Failed(startedAt, stopwatch.Elapsed, message);
            }

            return new ScanResult(updates, startedAt, stopwatch.Elapsed, true);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            TryKill(process);
            stopwatch.Stop();
            return ScanResult.Failed(startedAt, stopwatch.Elapsed, "WinGet не ответил за 30 секунд.");
        }
        catch (OperationCanceledException)
        {
            stopwatch.Stop();
            throw;
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            stopwatch.Stop();
            return ScanResult.Failed(startedAt, stopwatch.Elapsed, $"WinGet недоступен. {exception.Message}");
        }
        finally
        {
            process?.Dispose();
        }
    }

    private static void TryKill(Process? process)
    {
        try
        {
            if (process is not null && !process.HasExited) process.Kill(entireProcessTree: true);
        }
        catch
        {
            // Best-effort cleanup after a timeout.
        }
    }
}
