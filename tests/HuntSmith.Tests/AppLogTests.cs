using HuntSmith.Services;
using Microsoft.Extensions.Logging;
using Xunit;

public class AppLogTests
{
    [Fact]
    public void EachInstanceWritesToItsOwnTimestampedFile()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("huntsmith-log-test-");
        try
        {
            using AppLog first = new(directory.FullName);
            using AppLog second = new(directory.FullName);
            first.For<AppLogTests>().LogInformation("first session");
            second.For<AppLogTests>().LogInformation("second session");

            Assert.NotEqual(first.Path, second.Path);
            Assert.Matches(@"^HuntSmith-\d{8}T\d{6}\.\d{7}Z-.+\.log$", Path.GetFileName(first.Path));
            Assert.DoesNotContain("second session", File.ReadAllText(first.Path));
            Assert.Contains("second session", File.ReadAllText(second.Path));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void WritesAllLabelsAndPublishesOnlyStatusEvents()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("huntsmith-log-test-");
        try
        {
            using AppLog log = new(directory.FullName);
            List<(LogLevel, string)> statuses = [];
            log.Status += (level, message) => statuses.Add((level, message));
            ILogger<AppLogTests> logger = log.For<AppLogTests>();
            logger.LogInformation("diagnostic");
            logger.LogInformation(AppLog.UI, "clicked");
            logger.LogInformation(AppLog.Display, "refreshed");
            logger.LogWarning("blocked");
            logger.LogError(new InvalidOperationException("private detail"), "failed");

            string content = File.ReadAllText(log.Path);
            Assert.Contains("[INFO]", content);
            Assert.Contains("[UI]", content);
            Assert.Contains("[Display]", content);
            Assert.Contains("[WARN]", content);
            Assert.Contains("[ERROR]", content);
            Assert.Contains("private detail", content);
            Assert.Equal(new[] { LogLevel.Information, LogLevel.Warning, LogLevel.Error },
                statuses.Select(status => status.Item1));
            Assert.DoesNotContain("private detail", statuses[2].Item2);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
