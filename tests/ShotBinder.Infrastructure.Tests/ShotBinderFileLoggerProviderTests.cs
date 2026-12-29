using Microsoft.Extensions.Logging;
using ShotBinder.Infrastructure.Diagnostics;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ShotBinderFileLoggerProviderTests
{
    [Fact]
    public void WritesInformationAndExceptionEntriesToDailyFile()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            using (var provider = new ShotBinderFileLoggerProvider(directory))
            using (var factory = LoggerFactory.Create(logging =>
                   {
                       logging.SetMinimumLevel(LogLevel.Information);
                       logging.AddProvider(provider);
                   }))
            {
                var logger = factory.CreateLogger("ShotBinder.Tests");
                logger.LogInformation(new EventId(1201, "Startup"), "Started {Mode}", "Local");
                logger.LogError(
                    new InvalidOperationException("diagnostic failure"),
                    "Operation {Operation} failed",
                    "OpenProject");
            }

            var logFile = Assert.Single(Directory.GetFiles(directory, "shotbinder-*.log"));
            var content = File.ReadAllText(logFile);

            Assert.Contains("[Information] [ShotBinder.Tests] EventId=1201 (Startup)", content);
            Assert.Contains("Started Local", content);
            Assert.Contains("[Error] [ShotBinder.Tests]", content);
            Assert.Contains("Operation OpenProject failed", content);
            Assert.Contains("diagnostic failure", content);
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void RotatesFilesAndRespectsDailyFileLimit()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            using (var provider = new ShotBinderFileLoggerProvider(
                       directory,
                       maximumFileSizeBytes: 512,
                       maximumFilesPerDay: 2))
            using (var factory = LoggerFactory.Create(logging =>
                   {
                       logging.SetMinimumLevel(LogLevel.Information);
                       logging.AddProvider(provider);
                   }))
            {
                var logger = factory.CreateLogger("ShotBinder.Rotation");
                for (var index = 0; index < 40; index++)
                {
                    logger.LogInformation("Event {Index} payload {Payload}", index, new string('x', 48));
                }
            }

            var logFiles = Directory.GetFiles(directory, "shotbinder-*.log");
            Assert.Equal(2, logFiles.Length);
            Assert.All(logFiles, path => Assert.InRange(new FileInfo(path).Length, 1L, 512L));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public async Task WritesConcurrentEntriesWithoutInterleaving()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            using (var provider = new ShotBinderFileLoggerProvider(directory))
            using (var factory = LoggerFactory.Create(logging =>
                   {
                       logging.SetMinimumLevel(LogLevel.Information);
                       logging.AddProvider(provider);
                   }))
            {
                var logger = factory.CreateLogger("ShotBinder.Concurrency");
                var tasks = Enumerable.Range(0, 4)
                    .Select(worker => Task.Run(() =>
                    {
                        for (var index = 0; index < 25; index++)
                        {
                            logger.LogInformation("Worker {Worker} entry {Entry}", worker, index);
                        }
                    }));

                await Task.WhenAll(tasks);
            }

            var logFile = Assert.Single(Directory.GetFiles(directory, "shotbinder-*.log"));
            var lines = File.ReadAllLines(logFile);

            Assert.Equal(100, lines.Length);
            Assert.All(lines, line => Assert.Contains("[ShotBinder.Concurrency]", line));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void RemovesExpiredLogsWhenWriting()
    {
        var directory = CreateTemporaryDirectory();

        try
        {
            var expiredLog = Path.Combine(directory, "shotbinder-20000101.log");
            File.WriteAllText(expiredLog, "expired");
            File.SetLastWriteTimeUtc(expiredLog, DateTime.UtcNow.AddDays(-8));

            using (var provider = new ShotBinderFileLoggerProvider(directory, retentionDays: 7))
            using (var factory = LoggerFactory.Create(logging =>
                   {
                       logging.SetMinimumLevel(LogLevel.Information);
                       logging.AddProvider(provider);
                   }))
            {
                factory.CreateLogger("ShotBinder.Retention").LogInformation("Retention sweep");
            }

            Assert.False(File.Exists(expiredLog));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ShotBinder-Logs-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteTemporaryDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
