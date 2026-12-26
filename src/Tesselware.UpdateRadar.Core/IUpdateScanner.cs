using Tesselware.UpdateRadar.Core.Models;

namespace Tesselware.UpdateRadar.Core.Services;

public interface IUpdateScanner
{
    Task<ScanResult> ScanAsync(CancellationToken cancellationToken = default);
}
