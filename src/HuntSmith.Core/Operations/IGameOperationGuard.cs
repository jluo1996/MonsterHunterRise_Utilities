using HuntSmith.Core.Catalog;

namespace HuntSmith.Core.Operations;

public interface IGameOperationGuard
{
    Task<string?> GetBlockReasonAsync(GameInstallation installation, CancellationToken ct);
}
