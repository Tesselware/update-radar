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

public sealed class AppState
{
    public int SchemaVersion { get; set; } = 2;
    public bool HasCompletedOnboarding { get; set; }
    public string AppVersion { get; set; } = "0.3.0";
    public string ActiveProfileId { get; set; } = "default";
    public List<UserProfile> Profiles { get; set; } = [UserProfile.Default()];
    public List<UpdateCandidate> CachedUpdates { get; set; } = [];
    public List<ScanHistoryEntry> ScanHistory { get; set; } = [];
    public List<InstallJobRecord> InstallHistory { get; set; } = [];
    public DateTimeOffset? LastScanAt { get; set; }
}

public sealed class UserProfile
{
    public string Id { get; set; } = "default";
    public string Name { get; set; } = "Основной профиль";
    public string Locale { get; set; } = "ru-RU";
    public string Theme { get; set; } = "Light";
    public bool AutoScanEnabled { get; set; }
    public int AutoScanMinutes { get; set; } = 60;
    public bool NotificationsEnabled { get; set; } = true;
    public bool GlobalHotkeyEnabled { get; set; }
    public string GlobalHotkey { get; set; } = "Ctrl+Alt+U";

    public static UserProfile Default() => new();
}

public sealed class ScanHistoryEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset FinishedAt { get; set; }
    public bool Succeeded { get; set; }
    public int UpdateCount { get; set; }
    public long DurationMs { get; set; }
    public string? ErrorMessage { get; set; }
}

public enum InstallJobStatus
{
    Preview,
    Confirmed,
    Running,
    Succeeded,
    Failed,
    Cancelled,
    RequiresRestart
}

public sealed class InstallJobRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public UpdateCandidate Update { get; set; } = new("", "", "", "", "", UpdateSeverity.Medium, false);
    public InstallJobStatus Status { get; set; } = InstallJobStatus.Preview;
    public int Progress { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public string? Output { get; set; }
    public string? SnapshotPath { get; set; }
}

public sealed record InstallProgress(int Percent, string Phase, string? OutputLine = null);

public sealed record InstallResult(bool Succeeded, int ExitCode, string Output, string? ErrorMessage = null)
{
    public bool RequiresRestart => Output.Contains("restart", StringComparison.OrdinalIgnoreCase)
        || Output.Contains("перезапуск", StringComparison.OrdinalIgnoreCase);
}
