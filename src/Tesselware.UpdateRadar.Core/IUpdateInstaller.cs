using Tesselware.UpdateRadar.Core.Models;

namespace Tesselware.UpdateRadar.Core.Services;

public interface IUpdateInstaller
{
    Task<InstallResult> InstallAsync(
        UpdateCandidate update,
        IProgress<InstallProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
