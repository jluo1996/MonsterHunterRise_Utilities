using System.Reflection;

namespace HuntSmith.Services;

public static class AppVersionProvider
{
    public static string GetVersion()
    {
        Assembly assembly = typeof(AppVersionProvider).Assembly;
        string? informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            int plus = informational.IndexOf('+');
            return plus >= 0 ? informational[..plus] : informational;
        }
        return assembly.GetName().Version?.ToString() ?? "Unknown";
    }
}
