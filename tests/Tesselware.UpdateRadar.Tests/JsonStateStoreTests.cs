using Tesselware.UpdateRadar.Core.Models;
using Tesselware.UpdateRadar.Core.Persistence;
using Xunit;

namespace Tesselware.UpdateRadar.Tests;

public sealed class JsonStateStoreTests
{
    [Fact]
    public async Task PersistsProfilesHistoryAndCachedUpdates()
    {
        var root = Path.Combine(Path.GetTempPath(), "tesselware-tests", Guid.NewGuid().ToString("N"));
        var path = Path.Combine(root, "state.json");
        try
        {
            var store = new JsonStateStore(path);
            var state = new AppState
            {
                ActiveProfileId = "work",
                Profiles = [new UserProfile { Id = "work", Name = "Работа", AutoScanEnabled = true, AutoScanMinutes = 15 }],
                CachedUpdates = [new UpdateCandidate("Demo", "Demo.App", "1.0", "1.1", "winget", UpdateSeverity.Medium, false)],
                ScanHistory = [new ScanHistoryEntry { Succeeded = true, UpdateCount = 1 }]
            };

            await store.SaveAsync(state);
            var loaded = await store.LoadAsync();

            Assert.Equal("work", loaded.ActiveProfileId);
            Assert.Equal("Работа", loaded.Profiles[0].Name);
            Assert.True(loaded.Profiles[0].AutoScanEnabled);
            Assert.Single(loaded.CachedUpdates);
            Assert.Single(loaded.ScanHistory);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task CorruptStateIsMovedAsideAndFreshStateIsReturned()
    {
        var root = Path.Combine(Path.GetTempPath(), "tesselware-tests", Guid.NewGuid().ToString("N"));
        var path = Path.Combine(root, "state.json");
        Directory.CreateDirectory(root);
        await File.WriteAllTextAsync(path, "{ invalid json");
        try
        {
            var store = new JsonStateStore(path);
            var loaded = await store.LoadAsync();

            Assert.NotNull(loaded);
            Assert.NotEmpty(Directory.GetFiles(root, "state.json.corrupt-*"));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }
}
