using System.Security.Cryptography;

namespace HuntSmith.Core.Updates;

public interface IUpdateDownloader
{
    Task<string> DownloadAsync(ReleaseInfo release, IProgress<double> progress, CancellationToken ct);
}

public sealed class UpdateDownloader(HttpClient http, string targetDirectory) : IUpdateDownloader
{
    public async Task<string> DownloadAsync(ReleaseInfo release, IProgress<double> progress, CancellationToken ct)
    {
        if (release.MsiUrl is null)
        {
            throw new InvalidOperationException("Release has no installer.");
        }

        _ = Directory.CreateDirectory(targetDirectory);
        string safeTag = string.Concat(release.Tag.Where(c => char.IsLetterOrDigit(c) || c is '.' or '-'));
        string path = Path.Combine(targetDirectory, $"HuntSmith-{safeTag}.msi");

        using HttpRequestMessage request = new(HttpMethod.Get, release.MsiUrl);
        request.Headers.UserAgent.ParseAdd("HuntSmith-Updater");
        using HttpResponseMessage response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        _ = response.EnsureSuccessStatusCode();
        long? total = response.Content.Headers.ContentLength;

        try
        {
            await using (Stream source = await response.Content.ReadAsStreamAsync(ct))
            await using (FileStream target = File.Create(path))
            {
                byte[] buffer = new byte[81920];
                long done = 0;
                int read;
                while ((read = await source.ReadAsync(buffer, ct)) > 0)
                {
                    await target.WriteAsync(buffer.AsMemory(0, read), ct);
                    done += read;
                    if (total is > 0)
                    {
                        progress.Report((double)done / total.Value);
                    }
                }
            }

            if (release.MsiSha256 is { } expected)
            {
                await using FileStream check = File.OpenRead(path);
                string actual = Convert.ToHexString(await SHA256.HashDataAsync(check, ct));
                if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("The downloaded installer failed its integrity check.");
                }
            }
            progress.Report(1.0);
            return path;
        }
        catch
        {
            try { File.Delete(path); } catch (IOException) { }
            throw;
        }
    }
}
