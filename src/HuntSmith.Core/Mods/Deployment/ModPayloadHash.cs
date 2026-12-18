using System.Security.Cryptography;

namespace HuntSmith.Core.Mods.Deployment;

internal static class ModPayloadHash
{
    internal static async Task<string> HashAsync(Stream stream, CancellationToken ct)
    {
        byte[] hash = await SHA256.HashDataAsync(stream, ct).ConfigureAwait(false);
        return Convert.ToHexString(hash);
    }

    internal static async Task<string> HashFileAsync(string path, CancellationToken ct)
    {
        await using FileStream stream = File.OpenRead(path);
        return await HashAsync(stream, ct).ConfigureAwait(false);
    }
}
