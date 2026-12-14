using HuntSmith.Core.Catalog;

namespace HuntSmith.Core.Operations;

public sealed record ModOperationContext(GameInstallation Installation, ModItemModel Mod);
