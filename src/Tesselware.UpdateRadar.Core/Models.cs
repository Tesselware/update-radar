namespace Tesselware.UpdateRadar.Core.Models;

public enum UpdateSeverity
{
    Low,
    Medium,
    High,
    Critical
}

public sealed record UpdateCandidate(
    string Name,
    string Id,
    string InstalledVersion,
    string AvailableVersion,
    string Source,
    UpdateSeverity Severity,
    bool RequiresRestart,
    string? Notes = null);

public sealed record ScanResult(
    IReadOnlyList<UpdateCandidate> Updates,
    DateTimeOffset ScannedAt,
    TimeSpan Duration,
    bool Succeeded,
    string? ErrorMessage = null)
{
    public static ScanResult Failed(DateTimeOffset scannedAt, TimeSpan duration, string errorMessage) =>
        new([], scannedAt, duration, false, errorMessage);
}
