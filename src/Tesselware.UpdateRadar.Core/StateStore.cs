using System.Text.Json;
using System.Text.Json.Serialization;
using Tesselware.UpdateRadar.Core.Models;

namespace Tesselware.UpdateRadar.Core.Persistence;

public interface IStateStore
{
    string StatePath { get; }
    Task<AppState> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppState state, CancellationToken cancellationToken = default);
    Task<string> SaveInstallSnapshotAsync(UpdateCandidate update, CancellationToken cancellationToken = default);
    Task ClearAsync(CancellationToken cancellationToken = default);
}

public sealed class JsonStateStore : IStateStore
{
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonStateStore(string? statePath = null)
    {
        StatePath = statePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Tesselware Labs",
            "Update Radar",
            "state.json");
    }

    public string StatePath { get; }
    public string RootPath => Path.GetDirectoryName(StatePath)!;

    public async Task<AppState> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(StatePath))
        {
            return new AppState();
        }

        try
        {
            await using var stream = File.OpenRead(StatePath);
            var state = await JsonSerializer.DeserializeAsync<AppState>(stream, _jsonOptions, cancellationToken);
            return Normalize(state ?? new AppState());
        }
        catch (JsonException)
        {
            var backup = $"{StatePath}.corrupt-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}";
            Directory.CreateDirectory(RootPath);
            File.Move(StatePath, backup, true);
            return new AppState();
        }
    }

    public async Task SaveAsync(AppState state, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(RootPath);
        var temporaryPath = $"{StatePath}.{Guid.NewGuid():N}.tmp";
        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer.SerializeAsync(stream, Normalize(state), _jsonOptions, cancellationToken);
        }

        File.Move(temporaryPath, StatePath, true);
    }

    public async Task<string> SaveInstallSnapshotAsync(UpdateCandidate update, CancellationToken cancellationToken = default)
    {
        var snapshotDirectory = Path.Combine(RootPath, "snapshots");
        Directory.CreateDirectory(snapshotDirectory);
        var path = Path.Combine(snapshotDirectory, $"{DateTimeOffset.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}.json");
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, update, _jsonOptions, cancellationToken);
        return path;
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        if (File.Exists(StatePath))
        {
            File.Delete(StatePath);
        }

        return Task.CompletedTask;
    }

    private static AppState Normalize(AppState state)
    {
        state.SchemaVersion = Math.Max(state.SchemaVersion, 2);
        state.AppVersion ??= "0.3.0";
        state.Profiles ??= [];
        if (state.Profiles.Count == 0)
        {
            state.Profiles.Add(UserProfile.Default());
        }

        state.CachedUpdates ??= [];
        state.ScanHistory ??= [];
        state.InstallHistory ??= [];
        if (string.IsNullOrWhiteSpace(state.ActiveProfileId) || state.Profiles.All(profile => profile.Id != state.ActiveProfileId))
        {
            state.ActiveProfileId = state.Profiles[0].Id;
        }

        return state;
    }
}
