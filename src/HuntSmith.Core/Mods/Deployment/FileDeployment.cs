namespace HuntSmith.Core.Mods.Deployment;

internal sealed record PayloadFile(string RelativePath, string Source, byte[]? Rendered = null)
{
    internal Stream Open()
    {
        return Rendered is null ? File.OpenRead(Source) : new MemoryStream(Rendered, writable: false);
    }
}

internal static class FileDeployment
{
    internal static PayloadFile[] Load(string root, string folder, string destination)
    {
        string source = Resolve(root, folder);
        List<PayloadFile> files = [];
        Walk(source);
        return files.Count > 0 ? [.. files] : throw new IOException($"Empty mod payload: {folder}");

        void Walk(string directory)
        {
            foreach (string entry in Directory.EnumerateFileSystemEntries(directory))
            {
                FileAttributes attributes = File.GetAttributes(entry);
                RejectLink(entry, attributes);
                if (attributes.HasFlag(FileAttributes.Directory))
                {
                    Walk(entry);
                }
                else
                {
                    files.Add(new(Path.Combine(destination, Path.GetRelativePath(source, entry)), entry));
                }
            }
        }
    }

    internal static string Resolve(string root, string relative)
    {
        if (!Path.IsPathFullyQualified(root) || Path.IsPathRooted(relative))
        {
            throw new IOException("Invalid deployment path.");
        }

        string full = Path.GetFullPath(Path.Combine(root, relative));
        string within = Path.GetRelativePath(root, full);
        if (within == ".." || within.StartsWith(".." + Path.DirectorySeparatorChar) || Path.IsPathRooted(within))
        {
            throw new IOException("Deployment path escapes its root.");
        }

        for (string? part = full; part is not null; part = Path.GetDirectoryName(part))
        {
            if (Attributes(part) is { } attributes)
            {
                RejectLink(part, attributes);
            }
        }

        return full;
    }

    internal static FileAttributes? Attributes(string path)
    {
        try { return File.GetAttributes(path); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    private static void RejectLink(string path, FileAttributes attributes)
    {
        if (attributes.HasFlag(FileAttributes.ReparsePoint))
        {
            throw new IOException($"Deployment cannot traverse a link: {path}");
        }
    }

    internal static async Task<bool> MatchesAsync(string path, PayloadFile payload, CancellationToken ct)
    {
        await using FileStream target = File.OpenRead(path);
        await using Stream source = payload.Open();
        if (source.Length != target.Length)
        {
            return false;
        }

        byte[] left = new byte[81920];
        byte[] right = new byte[left.Length];
        while (true)
        {
            int count = await source.ReadAtLeastAsync(left, left.Length, false, ct);
            if (await target.ReadAtLeastAsync(right, count, false, ct) != count ||
                !left.AsSpan(0, count).SequenceEqual(right.AsSpan(0, count)))
            {
                return false;
            }

            if (count < left.Length)
            {
                return target.ReadByte() == -1;
            }
        }
    }
}
