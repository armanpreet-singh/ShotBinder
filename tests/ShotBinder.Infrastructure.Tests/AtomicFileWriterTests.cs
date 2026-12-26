using System.Text;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class AtomicFileWriterTests
{
    [Fact]
    public async Task WritesProjectRelativeFileAndRemovesTemporaryFile()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var writer = new AtomicFileWriter(Path.Combine(temporaryDirectory, "Project"));
            const string content = "complete file content";

            await writer.WriteAsync(
                "Originals/session/capture.png",
                (stream, token) => stream.WriteAsync(Encoding.UTF8.GetBytes(content), token).AsTask(),
                cancellationToken);

            var destinationPath = Path.Combine(
                temporaryDirectory,
                "Project",
                "Originals",
                "session",
                "capture.png");
            Assert.Equal(content, await File.ReadAllTextAsync(destinationPath, cancellationToken));

            var stagingDirectory = Path.Combine(temporaryDirectory, "Project", ".shotbinder", "staging");
            Assert.Empty(Directory.GetFiles(stagingDirectory, "*", SearchOption.AllDirectories));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task CanWriteToAConfiguredStagingCategory()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var writer = new AtomicFileWriter(temporaryDirectory);

            await writer.WriteAsync(
                "Derived/capture/asset.png",
                (stream, token) => stream.WriteAsync(new byte[] { 1, 2, 3 }, token).AsTask(),
                cancellationToken,
                stagingDirectoryRelativePath: ".shotbinder/staging/derived");

            Assert.Equal(
                new byte[] { 1, 2, 3 },
                await File.ReadAllBytesAsync(Path.Combine(temporaryDirectory, "Derived", "capture", "asset.png"), cancellationToken));
            Assert.Empty(Directory.GetFiles(
                Path.Combine(temporaryDirectory, ".shotbinder", "staging"),
                "*",
                SearchOption.AllDirectories));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task DoesNotOverwriteAnExistingDestinationByDefault()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var destinationPath = Path.Combine(temporaryDirectory, "project.json");
            const string originalContent = "original";
            await File.WriteAllTextAsync(destinationPath, originalContent, cancellationToken);
            var writer = new AtomicFileWriter(temporaryDirectory);
            var callbackInvoked = false;

            await Assert.ThrowsAsync<IOException>(() => writer.WriteAsync(
                "project.json",
                (stream, token) =>
                {
                    callbackInvoked = true;
                    return stream.WriteAsync(Encoding.UTF8.GetBytes("replacement"), token).AsTask();
                },
                cancellationToken));

            Assert.False(callbackInvoked);
            Assert.Equal(originalContent, await File.ReadAllTextAsync(destinationPath, cancellationToken));
            AssertStagingDirectoryIsEmpty(temporaryDirectory);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task ReplacesExistingDestinationWhenExplicitlyEnabled()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var destinationPath = Path.Combine(temporaryDirectory, "project.json");
            await File.WriteAllTextAsync(destinationPath, "old content", cancellationToken);
            var writer = new AtomicFileWriter(temporaryDirectory);

            await writer.WriteAsync(
                "project.json",
                (stream, token) => stream.WriteAsync(Encoding.UTF8.GetBytes("new content"), token).AsTask(),
                cancellationToken,
                overwriteExisting: true);

            Assert.Equal("new content", await File.ReadAllTextAsync(destinationPath, cancellationToken));
            AssertStagingDirectoryIsEmpty(temporaryDirectory);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task PreservesExistingDestinationAndCleansTemporaryFileWhenWriterFails()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var destinationPath = Path.Combine(temporaryDirectory, "project.json");
            const string originalContent = "complete old content";
            await File.WriteAllTextAsync(destinationPath, originalContent, cancellationToken);
            var writer = new AtomicFileWriter(temporaryDirectory);
            var exception = new InvalidOperationException("synthetic write failure");

            var actualException = await Assert.ThrowsAsync<InvalidOperationException>(() => writer.WriteAsync(
                "project.json",
                async (stream, token) =>
                {
                    await stream.WriteAsync(Encoding.UTF8.GetBytes("partial new"), token);
                    throw exception;
                },
                cancellationToken,
                overwriteExisting: true));

            Assert.Same(exception, actualException);
            Assert.Equal(originalContent, await File.ReadAllTextAsync(destinationPath, cancellationToken));
            AssertStagingDirectoryIsEmpty(temporaryDirectory);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task LeavesNoDestinationOrTemporaryFileWhenWriterFailsForNewFile()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var writer = new AtomicFileWriter(temporaryDirectory);

            await Assert.ThrowsAsync<InvalidOperationException>(() => writer.WriteAsync(
                "Exports/package.zip",
                async (stream, token) =>
                {
                    await stream.WriteAsync(new byte[] { 1, 2, 3 }, token);
                    throw new InvalidOperationException("synthetic failure");
                },
                cancellationToken));

            Assert.False(File.Exists(Path.Combine(temporaryDirectory, "Exports", "package.zip")));
            AssertStagingDirectoryIsEmpty(temporaryDirectory);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task RemovesTemporaryFileWhenCancelledDuringContentWrite()
    {
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            using var cancellationTokenSource = new CancellationTokenSource();
            var writer = new AtomicFileWriter(temporaryDirectory);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => writer.WriteAsync(
                "Exports/package.zip",
                async (stream, token) =>
                {
                    await stream.WriteAsync(new byte[] { 1, 2, 3 }, token);
                    cancellationTokenSource.Cancel();
                    token.ThrowIfCancellationRequested();
                },
                cancellationTokenSource.Token));

            Assert.False(File.Exists(Path.Combine(temporaryDirectory, "Exports", "package.zip")));
            AssertStagingDirectoryIsEmpty(temporaryDirectory);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Theory]
    [InlineData("../outside.txt")]
    [InlineData("Originals/../../outside.txt")]
    [InlineData(@"..\outside.txt")]
    [InlineData("/outside.txt")]
    public async Task RejectsAbsoluteAndTraversalDestinationPaths(string relativePath)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var writer = new AtomicFileWriter(temporaryDirectory);

            await Assert.ThrowsAsync<ArgumentException>(() => writer.WriteAsync(
                relativePath,
                (stream, token) => Task.CompletedTask,
                cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task RejectsAStagingDirectoryOutsideTheProjectStagingRoot()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var writer = new AtomicFileWriter(temporaryDirectory);

            await Assert.ThrowsAsync<ArgumentException>(() => writer.WriteAsync(
                "Originals/capture.png",
                (stream, token) => Task.CompletedTask,
                cancellationToken,
                stagingDirectoryRelativePath: "Temp"));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task RejectsStagingAreaAsFinalDestination()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var writer = new AtomicFileWriter(temporaryDirectory);

            await Assert.ThrowsAsync<ArgumentException>(() => writer.WriteAsync(
                ".shotbinder/staging/capture.tmp",
                (stream, token) => Task.CompletedTask,
                cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task VerifiesFlushedTemporaryFileBeforeFinalRename()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var writer = new AtomicFileWriter(temporaryDirectory);
            var destinationPath = Path.Combine(temporaryDirectory, "Originals", "session", "capture.png");
            const string content = "complete staged image bytes";
            var verifierInvoked = false;

            await writer.WriteAsync(
                "Originals/session/capture.png",
                (stream, token) => stream.WriteAsync(Encoding.UTF8.GetBytes(content), token).AsTask(),
                cancellationToken,
                stagingDirectoryRelativePath: ".shotbinder/staging/captures",
                verifyStagedContentAsync: async (stagedStream, token) =>
                {
                    verifierInvoked = true;
                    Assert.False(File.Exists(destinationPath));
                    Assert.True(stagedStream.CanRead);
                    Assert.False(stagedStream.CanWrite);
                    Assert.True(stagedStream.CanSeek);

                    using var reader = new StreamReader(stagedStream, Encoding.UTF8, leaveOpen: true);
                    Assert.Equal(content, await reader.ReadToEndAsync(token));
                });

            Assert.True(verifierInvoked);
            Assert.Equal(content, await File.ReadAllTextAsync(destinationPath, cancellationToken));
            Assert.Empty(Directory.GetFiles(
                Path.Combine(temporaryDirectory, ".shotbinder", "staging"),
                "*",
                SearchOption.AllDirectories));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task DoesNotCommitDestinationWhenStagedFileVerificationFails()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var writer = new AtomicFileWriter(temporaryDirectory);
            var destinationPath = Path.Combine(temporaryDirectory, "Originals", "session", "capture.png");

            await Assert.ThrowsAsync<InvalidDataException>(() => writer.WriteAsync(
                "Originals/session/capture.png",
                (stream, token) => stream.WriteAsync(new byte[] { 1, 2, 3 }, token).AsTask(),
                cancellationToken,
                stagingDirectoryRelativePath: ".shotbinder/staging/captures",
                verifyStagedContentAsync: (stagedStream, token) =>
                    throw new InvalidDataException("synthetic staged-file verification failure")));

            Assert.False(File.Exists(destinationPath));
            Assert.Empty(Directory.GetFiles(
                Path.Combine(temporaryDirectory, ".shotbinder", "staging"),
                "*",
                SearchOption.AllDirectories));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task ConcurrentCreateOnlyWritesOneCompleteDestination()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var writer = new AtomicFileWriter(temporaryDirectory);
            var bothWritersReady = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var readyCount = 0;

            async Task<bool> TryWriteAsync(string content)
            {
                try
                {
                    await writer.WriteAsync(
                        "Exports/one.zip",
                        async (stream, token) =>
                        {
                            if (Interlocked.Increment(ref readyCount) == 2)
                            {
                                bothWritersReady.SetResult(true);
                            }

                            await bothWritersReady.Task.WaitAsync(token);
                            await stream.WriteAsync(Encoding.UTF8.GetBytes(content), token);
                        },
                        cancellationToken);
                    return true;
                }
                catch (IOException)
                {
                    return false;
                }
            }

            var results = await Task.WhenAll(
                TryWriteAsync("writer one"),
                TryWriteAsync("writer two"));

            Assert.Single(results, result => result);
            Assert.Single(results, result => !result);

            var writtenContent = await File.ReadAllTextAsync(
                Path.Combine(temporaryDirectory, "Exports", "one.zip"),
                cancellationToken);
            Assert.Contains(writtenContent, new[] { "writer one", "writer two" });
            AssertStagingDirectoryIsEmpty(temporaryDirectory);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ShotBinder-AtomicWriter-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static void AssertStagingDirectoryIsEmpty(string projectRootPath)
    {
        var stagingDirectory = Path.Combine(projectRootPath, ".shotbinder", "staging");
        Assert.Empty(Directory.GetFiles(stagingDirectory, "*", SearchOption.AllDirectories));
    }

    private static void DeleteTemporaryDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
