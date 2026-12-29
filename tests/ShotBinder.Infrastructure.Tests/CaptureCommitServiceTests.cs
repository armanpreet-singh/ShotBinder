using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Capture;
using ShotBinder.Infrastructure.Projects;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class CaptureCommitServiceTests
{
    [Fact]
    public async Task CommitsCaptureMetadataAndSha256ForVerifiedOriginal()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, "Capture session", cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var captureId = Guid.NewGuid();
            var staged = await StageCaptureAsync(workspace, session.Id, captureId, image, cancellationToken);
            var capturedUtc = new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);

            var committed = await new CaptureCommitService().CommitAsync(
                workspace.Project,
                session,
                staged,
                image,
                capturedUtc,
                sourceAppName: "Snipping Tool",
                cancellationToken: cancellationToken);

            var expectedHash = $"sha256:{Convert.ToHexString(SHA256.HashData(image.PngData.Span)).ToLowerInvariant()}";
            Assert.Equal(captureId, committed.Id);
            Assert.Equal(session.Id, committed.SessionId);
            Assert.Equal(1, committed.Sequence);
            Assert.Equal(capturedUtc, committed.CapturedUtc);
            Assert.Equal(TimeSpan.Zero, committed.CapturedUtc.Offset);
            Assert.Equal("Clipboard", committed.CaptureMethod);
            Assert.Equal(staged.RelativePath, committed.RelativePath);
            Assert.Equal($"Thumbnails/{session.Id:N}/{captureId:N}.png", committed.ThumbnailPath);
            Assert.Equal(image.Width, committed.Width);
            Assert.Equal(image.Height, committed.Height);
            Assert.Equal(image.ByteSize, committed.ByteSize);
            Assert.Equal("image/png", committed.MimeType);
            Assert.Equal(expectedHash, committed.Hash);
            Assert.Equal("Snipping Tool", committed.SourceAppName);

            var stored = await LoadCaptureAsync(workspace, captureId, cancellationToken);
            AssertCaptureEqual(committed, stored);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task AssignsTheSameSha256FingerprintToDistinctCapturesWithIdenticalSavedBytes()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(
                workspace,
                "Exact duplicate fingerprints",
                cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(
                cancellationToken);
            var service = new CaptureCommitService();

            var first = await CommitOneAsync(workspace, service, session, image, cancellationToken);
            var second = await CommitOneAsync(workspace, service, session, image, cancellationToken);

            Assert.NotEqual(first.Id, second.Id);
            Assert.NotEqual(first.RelativePath, second.RelativePath);

            var firstPath = Path.Combine(
                workspace.Project.RootPath,
                first.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            var secondPath = Path.Combine(
                workspace.Project.RootPath,
                second.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            var firstBytes = await File.ReadAllBytesAsync(firstPath, cancellationToken);
            var secondBytes = await File.ReadAllBytesAsync(secondPath, cancellationToken);
            var expectedHash =
                $"sha256:{Convert.ToHexString(SHA256.HashData(firstBytes)).ToLowerInvariant()}";

            Assert.Equal(firstBytes, secondBytes);
            Assert.Equal(first.Hash, second.Hash);
            Assert.Equal(expectedHash, first.Hash);
            Assert.Equal(expectedHash, second.Hash);

            var storedCaptures = await ListCapturesAsync(
                workspace,
                session.Id,
                cancellationToken);
            Assert.Collection(
                storedCaptures,
                capture => Assert.Equal(first.Hash, capture.Hash),
                capture => Assert.Equal(second.Hash, capture.Hash));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task SkipsProjectDuplicateWhenUserDeclinesAndOnlyDeletesNewCandidateFile()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var firstSession = await CreateCapturingSessionAsync(
                workspace,
                "Original capture session",
                cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(
                cancellationToken);
            var service = new CaptureCommitService();
            var first = await CommitOneAsync(
                workspace,
                service,
                firstSession,
                image,
                cancellationToken);
            var firstOriginalPath = Path.Combine(
                workspace.Project.RootPath,
                first.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            var firstOriginalBytes = await File.ReadAllBytesAsync(firstOriginalPath, cancellationToken);

            await new SessionLifecycleService().TransitionAsync(
                workspace.Project,
                firstSession,
                SessionState.Paused,
                cancellationToken);
            var secondReadySession = await CreateSessionAsync(
                workspace,
                "Duplicate candidate session",
                cancellationToken);
            var secondSession = await new SessionLifecycleService().TransitionAsync(
                workspace.Project,
                secondReadySession,
                SessionState.Capturing,
                cancellationToken);
            var duplicateId = Guid.NewGuid();
            var duplicateStaged = await StageCaptureAsync(
                workspace,
                secondSession.Id,
                duplicateId,
                image,
                cancellationToken);
            var duplicateOriginalPath = Path.Combine(
                workspace.Project.RootPath,
                duplicateStaged.RelativePath.Replace('/', Path.DirectorySeparatorChar));

            IReadOnlyList<CaptureItem>? promptedDuplicates = null;
            var skipped = await Assert.ThrowsAsync<DuplicateCaptureSkippedException>(
                () => service.CommitAsync(
                    workspace.Project,
                    secondSession,
                    duplicateStaged,
                    image,
                    DateTimeOffset.UtcNow,
                    cancellationToken: cancellationToken,
                    duplicateApprovalCallback: (duplicates, _) =>
                    {
                        promptedDuplicates = duplicates;
                        return Task.FromResult(false);
                    }));

            Assert.Single(skipped.DuplicateCaptures);
            Assert.Single(promptedDuplicates!);
            Assert.Equal(first.Id, promptedDuplicates![0].Id);
            Assert.Equal(first.SessionId, promptedDuplicates[0].SessionId);
            Assert.True(File.Exists(firstOriginalPath));
            Assert.Equal(
                firstOriginalBytes,
                await File.ReadAllBytesAsync(firstOriginalPath, cancellationToken));
            Assert.False(File.Exists(duplicateOriginalPath));

            await using var verificationConnection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            var projectCaptures = await new CaptureRepository(verificationConnection)
                .ListByHashAsync(first.Hash, cancellationToken);
            Assert.Single(projectCaptures);
            Assert.Equal(first.Id, projectCaptures[0].Id);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task KeepsProjectDuplicateWhenUserChoosesKeepAnotherCopy()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(
                workspace,
                "Keep duplicate capture",
                cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(
                cancellationToken);
            var service = new CaptureCommitService();
            var first = await CommitOneAsync(
                workspace,
                service,
                session,
                image,
                cancellationToken);
            var firstOriginalPath = Path.Combine(
                workspace.Project.RootPath,
                first.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            var firstOriginalBytes = await File.ReadAllBytesAsync(firstOriginalPath, cancellationToken);
            var duplicateStaged = await StageCaptureAsync(
                workspace,
                session.Id,
                Guid.NewGuid(),
                image,
                cancellationToken);

            var second = await service.CommitAsync(
                workspace.Project,
                session,
                duplicateStaged,
                image,
                DateTimeOffset.UtcNow,
                cancellationToken: cancellationToken,
                duplicateApprovalCallback: (duplicates, _) =>
                {
                    Assert.Single(duplicates);
                    Assert.Equal(first.Id, duplicates[0].Id);
                    return Task.FromResult(true);
                });

            Assert.NotEqual(first.Id, second.Id);
            Assert.Equal(first.Hash, second.Hash);
            Assert.True(File.Exists(firstOriginalPath));
            Assert.Equal(
                firstOriginalBytes,
                await File.ReadAllBytesAsync(firstOriginalPath, cancellationToken));
            Assert.True(File.Exists(Path.Combine(
                workspace.Project.RootPath,
                second.RelativePath.Replace('/', Path.DirectorySeparatorChar))));

            var storedCaptures = await ListCapturesAsync(
                workspace,
                session.Id,
                cancellationToken);
            Assert.Collection(
                storedCaptures,
                capture => Assert.Equal(first.Id, capture.Id),
                capture => Assert.Equal(second.Id, capture.Id));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task AssignsSequenceWithinEachSessionAndPreservesCaptureOrdering()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var firstSession = await CreateCapturingSessionAsync(workspace, "First session", cancellationToken);
            var secondReadySession = await CreateSessionAsync(workspace, "Second session", cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var service = new CaptureCommitService();

            var first = await CommitOneAsync(workspace, service, firstSession, image, cancellationToken);
            var second = await CommitOneAsync(workspace, service, firstSession, image, cancellationToken);
            _ = await new SessionLifecycleService().TransitionAsync(
                workspace.Project,
                firstSession,
                SessionState.Paused,
                cancellationToken);
            var secondSession = await new SessionLifecycleService().TransitionAsync(
                workspace.Project,
                secondReadySession,
                SessionState.Capturing,
                cancellationToken);
            var otherSession = await CommitOneAsync(workspace, service, secondSession, image, cancellationToken);

            Assert.Equal(1, first.Sequence);
            Assert.Equal(2, second.Sequence);
            Assert.Equal(1, otherSession.Sequence);

            await using var connection = await OpenWritableConnectionAsync(workspace.DatabasePath, cancellationToken);
            var firstSessionCaptures = await new CaptureRepository(connection)
                .ListBySessionIdAsync(firstSession.Id, cancellationToken);
            var secondSessionCaptures = await new CaptureRepository(connection)
                .ListBySessionIdAsync(secondSession.Id, cancellationToken);
            Assert.Collection(
                firstSessionCaptures,
                capture => Assert.Equal(first.Id, capture.Id),
                capture => Assert.Equal(second.Id, capture.Id));
            Assert.Collection(secondSessionCaptures, capture => Assert.Equal(otherSession.Id, capture.Id));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RefusesToCommitWhenExpectedSessionIsNotCapturing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var readySession = await CreateSessionAsync(workspace, "Ready session", cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var staged = await StageCaptureAsync(workspace, readySession.Id, Guid.NewGuid(), image, cancellationToken);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => new CaptureCommitService().CommitAsync(
                    workspace.Project,
                    readySession,
                    staged,
                    image,
                    DateTimeOffset.UtcNow,
                    cancellationToken: cancellationToken));

            Assert.Empty(await ListCapturesAsync(workspace, readySession.Id, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RefusesCommitWhenSessionWasPausedAfterCaptureWasStaged()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var capturingSession = await CreateCapturingSessionAsync(workspace, "Paused during staging", cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var staged = await StageCaptureAsync(
                workspace,
                capturingSession.Id,
                Guid.NewGuid(),
                image,
                cancellationToken);
            await new SessionLifecycleService().TransitionAsync(
                workspace.Project,
                capturingSession,
                SessionState.Paused,
                cancellationToken);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new CaptureCommitService().CommitAsync(
                    workspace.Project,
                    capturingSession,
                    staged,
                    image,
                    DateTimeOffset.UtcNow,
                    cancellationToken: cancellationToken));

            Assert.Empty(await ListCapturesAsync(workspace, capturingSession.Id, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsStagedCaptureForAnotherSession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var expectedSession = await CreateCapturingSessionAsync(workspace, "Expected session", cancellationToken);
            var otherSession = await CreateSessionAsync(workspace, "Other session", cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var staged = await StageCaptureAsync(
                workspace,
                otherSession.Id,
                Guid.NewGuid(),
                image,
                cancellationToken);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new CaptureCommitService().CommitAsync(
                    workspace.Project,
                    expectedSession,
                    staged,
                    image,
                    DateTimeOffset.UtcNow,
                    cancellationToken: cancellationToken));

            Assert.Empty(await ListCapturesAsync(workspace, expectedSession.Id, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsAStaleProjectSelectionWithoutCommittingMetadata()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);
        var staleProject = new Project(
            workspace.Project.Id,
            "Stale project name",
            workspace.Project.CreatedUtc,
            workspace.Project.RootPath,
            workspace.Project.SchemaVersion);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, "Session", cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var staged = await StageCaptureAsync(workspace, session.Id, Guid.NewGuid(), image, cancellationToken);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new CaptureCommitService().CommitAsync(
                    staleProject,
                    session,
                    staged,
                    image,
                    DateTimeOffset.UtcNow,
                    cancellationToken: cancellationToken));

            Assert.Empty(await ListCapturesAsync(workspace, session.Id, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsProjectDatabaseMetadataMismatchWithoutCreatingCapture()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, "Session", cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var staged = await StageCaptureAsync(workspace, session.Id, Guid.NewGuid(), image, cancellationToken);

            await using (var connection = await OpenWritableConnectionAsync(workspace.DatabasePath, cancellationToken))
            {
                await using var command = connection.CreateCommand();
                command.CommandText = "UPDATE Projects SET Name = 'Changed outside descriptor' WHERE Id = $id;";
                command.Parameters.AddWithValue("$id", workspace.Project.Id.ToString("N"));
                Assert.Equal(1, await command.ExecuteNonQueryAsync(cancellationToken));
            }

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new CaptureCommitService().CommitAsync(
                    workspace.Project,
                    session,
                    staged,
                    image,
                    DateTimeOffset.UtcNow,
                    cancellationToken: cancellationToken));

            Assert.Empty(await ListCapturesAsync(workspace, session.Id, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsMissingOriginalFileWithoutCreatingCaptureMetadata()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, "Missing file", cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var staged = await StageCaptureAsync(workspace, session.Id, Guid.NewGuid(), image, cancellationToken);
            var originalPath = Path.Combine(
                workspace.Project.RootPath,
                staged.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            File.Delete(originalPath);

            await Assert.ThrowsAsync<FileNotFoundException>(
                () => new CaptureCommitService().CommitAsync(
                    workspace.Project,
                    session,
                    staged,
                    image,
                    DateTimeOffset.UtcNow,
                    cancellationToken: cancellationToken));

            Assert.Empty(await ListCapturesAsync(workspace, session.Id, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsOriginalFileThatNoLongerMatchesTheValidatedPng()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, "Modified file", cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var staged = await StageCaptureAsync(workspace, session.Id, Guid.NewGuid(), image, cancellationToken);
            var originalPath = Path.Combine(
                workspace.Project.RootPath,
                staged.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            var changedBytes = image.PngData.ToArray();
            changedBytes[^1] ^= 0x01;
            await File.WriteAllBytesAsync(originalPath, changedBytes, cancellationToken);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new CaptureCommitService().CommitAsync(
                    workspace.Project,
                    session,
                    staged,
                    image,
                    DateTimeOffset.UtcNow,
                    cancellationToken: cancellationToken));

            Assert.Empty(await ListCapturesAsync(workspace, session.Id, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RefusesUnsupportedDatabaseSchemaWithoutChangingSchemaVersion()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, "Unsupported schema", cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var staged = await StageCaptureAsync(workspace, session.Id, Guid.NewGuid(), image, cancellationToken);

            await using (var connection = await OpenWritableConnectionAsync(workspace.DatabasePath, cancellationToken))
            {
                await using var command = connection.CreateCommand();
                command.CommandText = $"PRAGMA user_version = {ProjectDatabaseSchemaVersionManager.CurrentVersion + 1};";
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new CaptureCommitService().CommitAsync(
                    workspace.Project,
                    session,
                    staged,
                    image,
                    DateTimeOffset.UtcNow,
                    cancellationToken: cancellationToken));

            await using var verificationConnection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            Assert.Equal(
                ProjectDatabaseSchemaVersionManager.CurrentVersion + 1,
                await ProjectDatabaseSchemaVersionManager.GetVersionAsync(
                    verificationConnection,
                    cancellationToken));
            Assert.Empty(await ListCapturesAsync(workspace, session.Id, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsNonUtcTimestampBeforeCreatingCaptureMetadata()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, "Timestamp", cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var staged = await StageCaptureAsync(workspace, session.Id, Guid.NewGuid(), image, cancellationToken);

            await Assert.ThrowsAsync<ArgumentException>(
                () => new CaptureCommitService().CommitAsync(
                    workspace.Project,
                    session,
                    staged,
                    image,
                    new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.FromHours(5.5)),
                    cancellationToken: cancellationToken));

            Assert.Empty(await ListCapturesAsync(workspace, session.Id, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RollsBackDuplicateCaptureIdAndKeepsExistingMetadata()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, "Duplicate id", cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var captureId = Guid.NewGuid();
            var staged = await StageCaptureAsync(workspace, session.Id, captureId, image, cancellationToken);
            var service = new CaptureCommitService();
            var notificationCount = 0;
            service.CaptureCommitted += _ => notificationCount++;

            var original = await service.CommitAsync(
                workspace.Project,
                session,
                staged,
                image,
                DateTimeOffset.UtcNow,
                cancellationToken: cancellationToken);

            await Assert.ThrowsAsync<SqliteException>(
                () => service.CommitAsync(
                    workspace.Project,
                    session,
                    staged,
                    image,
                    DateTimeOffset.UtcNow.AddSeconds(1),
                    cancellationToken: cancellationToken));

            var captures = await ListCapturesAsync(workspace, session.Id, cancellationToken);
            var stored = Assert.Single(captures);
            AssertCaptureEqual(original, stored);
            Assert.Equal(1, notificationCount);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task CommitsImportedFileAsManualImportWithoutChangingSourceFile()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(
                workspace,
                "Manual import session",
                cancellationToken);
            var clipboardImage = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(
                cancellationToken);
            var sourceFilePath = Path.Combine(workspace.WorkspacePath, "selected.png");
            await File.WriteAllBytesAsync(
                sourceFilePath,
                clipboardImage.PngData.ToArray(),
                cancellationToken);
            var sourceBytes = await File.ReadAllBytesAsync(sourceFilePath, cancellationToken);

            var image = await new ImageFileImporter().ImportAsync(
                await Windows.Storage.StorageFile.GetFileFromPathAsync(sourceFilePath),
                cancellationToken);
            Assert.Equal(CaptureImageSourceFormat.ImportedFile, image.SourceFormat);

            var staged = await new CaptureFileStager(workspace.Project.RootPath).StageAsync(
                session.Id,
                Guid.NewGuid(),
                image,
                cancellationToken);
            var capturedUtc = new DateTimeOffset(2026, 12, 29, 10, 30, 0, TimeSpan.Zero);
            var committed = await new CaptureCommitService().CommitAsync(
                workspace.Project,
                session,
                staged,
                image,
                capturedUtc,
                captureMethod: "ManualImport",
                cancellationToken: cancellationToken);

            Assert.Equal("ManualImport", committed.CaptureMethod);
            Assert.Equal(1, committed.Sequence);
            Assert.Equal(capturedUtc, committed.CapturedUtc);
            Assert.Equal(TimeSpan.Zero, committed.CapturedUtc.Offset);
            Assert.Equal(staged.RelativePath, committed.RelativePath);
            Assert.Equal(image.Width, committed.Width);
            Assert.Equal(image.Height, committed.Height);
            Assert.Equal(image.ByteSize, committed.ByteSize);
            Assert.Equal(image.MimeType, committed.MimeType);
            Assert.Equal("image/png", committed.MimeType);
            var expectedHash = $"sha256:{Convert.ToHexString(SHA256.HashData(image.PngData.Span)).ToLowerInvariant()}";
            Assert.Equal(expectedHash, committed.Hash);
            Assert.Equal(sourceBytes, await File.ReadAllBytesAsync(sourceFilePath, cancellationToken));
            var stored = await LoadCaptureAsync(workspace, committed.Id, cancellationToken);
            AssertCaptureEqual(committed, stored);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task SerializesConcurrentCaptureCommitsAndAssignsUniqueSequences()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(
                workspace,
                "Concurrent clipboard and import",
                cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(
                cancellationToken);
            var service = new CaptureCommitService();

            var pendingCommits = Enumerable.Range(0, 5)
                .Select(_ => CommitOneAsync(
                    workspace,
                    service,
                    session,
                    image,
                    cancellationToken))
                .ToArray();

            var committed = await Task.WhenAll(pendingCommits);
            Assert.Equal(5, committed.Length);
            Assert.Equal(
                Enumerable.Range(1, 5),
                committed.Select(capture => capture.Sequence).Order());

            var stored = await ListCapturesAsync(
                workspace,
                session.Id,
                cancellationToken);
            Assert.Equal(5, stored.Count);
            Assert.Equal(
                Enumerable.Range(1, 5),
                stored.Select(capture => capture.Sequence));
            Assert.Equal(5, stored.Select(capture => capture.Id).Distinct().Count());
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task GeneratesAndPersistsThumbnailAtReservedPathWithoutChangingOriginalOrMetadata()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(
                workspace,
                "Thumbnail persistence",
                cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(
                cancellationToken);
            var commitService = new CaptureCommitService();
            var capture = await CommitOneAsync(
                workspace,
                commitService,
                session,
                image,
                cancellationToken);
            var originalPath = Path.Combine(
                workspace.Project.RootPath,
                capture.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            var originalBytes = await File.ReadAllBytesAsync(originalPath, cancellationToken);

            var persistedPath = await commitService.CreateThumbnailPersistenceService()
                .GenerateAndPersistAsync(
                    workspace.Project,
                    capture,
                    cancellationToken);

            var expectedPath = $"Thumbnails/{session.Id:N}/{capture.Id:N}.png";
            Assert.Equal(expectedPath, persistedPath);
            var thumbnailPath = Path.Combine(
                workspace.Project.RootPath,
                expectedPath.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(thumbnailPath));
            var thumbnailBytes = await File.ReadAllBytesAsync(thumbnailPath, cancellationToken);
            Assert.True(thumbnailBytes.AsSpan().StartsWith(
                new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
            Assert.InRange(thumbnailBytes.Length, 1, CaptureThumbnailGenerator.MaximumThumbnailBytes);
            Assert.Equal(originalBytes, await File.ReadAllBytesAsync(originalPath, cancellationToken));

            var storedCapture = await LoadCaptureAsync(workspace, capture.Id, cancellationToken);
            AssertCaptureEqual(capture, storedCapture);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RegeneratesAnExistingThumbnailByAtomicallyReplacingItsBytes()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(
                workspace,
                "Thumbnail regeneration",
                cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(
                cancellationToken);
            var commitService = new CaptureCommitService();
            var capture = await CommitOneAsync(
                workspace,
                commitService,
                session,
                image,
                cancellationToken);
            var thumbnailPath = Path.Combine(
                workspace.Project.RootPath,
                capture.ThumbnailPath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(thumbnailPath)!);
            await File.WriteAllBytesAsync(thumbnailPath, "stale thumbnail"u8.ToArray(), cancellationToken);

            var persistedPath = await commitService.CreateThumbnailPersistenceService()
                .GenerateAndPersistAsync(
                    workspace.Project,
                    capture,
                    cancellationToken);

            Assert.Equal(capture.ThumbnailPath, persistedPath);
            var regeneratedBytes = await File.ReadAllBytesAsync(thumbnailPath, cancellationToken);
            Assert.True(regeneratedBytes.AsSpan().StartsWith(
                new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
            Assert.NotEqual("stale thumbnail"u8.ToArray(), regeneratedBytes);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RefusesToGenerateThumbnailWhenOriginalHashNoLongerMatchesMetadata()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(
                workspace,
                "Tampered thumbnail source",
                cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(
                cancellationToken);
            var commitService = new CaptureCommitService();
            var capture = await CommitOneAsync(
                workspace,
                commitService,
                session,
                image,
                cancellationToken);
            var originalPath = Path.Combine(
                workspace.Project.RootPath,
                capture.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            await File.WriteAllTextAsync(originalPath, "tampered original", cancellationToken);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => commitService.CreateThumbnailPersistenceService().GenerateAndPersistAsync(
                    workspace.Project,
                    capture,
                    cancellationToken));

            var thumbnailPath = Path.Combine(
                workspace.Project.RootPath,
                capture.ThumbnailPath.Replace('/', Path.DirectorySeparatorChar));
            Assert.False(File.Exists(thumbnailPath));
            var storedCapture = await LoadCaptureAsync(workspace, capture.Id, cancellationToken);
            AssertCaptureEqual(capture, storedCapture);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RefusesToPersistThumbnailAfterTheCaptureHasBeenUndone()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(
                workspace,
                "Removed before thumbnail",
                cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(
                cancellationToken);
            var commitService = new CaptureCommitService();
            var capture = await CommitOneAsync(
                workspace,
                commitService,
                session,
                image,
                cancellationToken);
            var undoService = commitService.CreateUndoService();
            var undone = await undoService.UndoLatestAsync(
                workspace.Project,
                session,
                cancellationToken);
            Assert.NotNull(undone);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => commitService.CreateThumbnailPersistenceService().GenerateAndPersistAsync(
                    workspace.Project,
                    capture,
                    cancellationToken));

            var thumbnailPath = Path.Combine(
                workspace.Project.RootPath,
                capture.ThumbnailPath.Replace('/', Path.DirectorySeparatorChar));
            Assert.False(File.Exists(thumbnailPath));
            Assert.Empty(await ListCapturesAsync(workspace, session.Id, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task SerializesThumbnailPersistenceWithUndoSoNoOrphanPreviewRemains()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(
                workspace,
                "Thumbnail and undo race",
                cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(
                cancellationToken);
            var commitService = new CaptureCommitService();
            var capture = await CommitOneAsync(
                workspace,
                commitService,
                session,
                image,
                cancellationToken);
            var thumbnailService = commitService.CreateThumbnailPersistenceService();
            var undoService = commitService.CreateUndoService();

            var thumbnailTask = thumbnailService.GenerateAndPersistAsync(
                workspace.Project,
                capture,
                cancellationToken);
            var undoTask = undoService.UndoLatestAsync(
                workspace.Project,
                session,
                cancellationToken);

            var undone = await undoTask;
            Assert.NotNull(undone);
            try
            {
                _ = await thumbnailTask;
            }
            catch (InvalidDataException)
            {
                // Undo may win the shared operation gate. In that case the thumbnail
                // service rechecks the row and declines to create a preview for a deleted capture.
            }

            var originalPath = Path.Combine(
                workspace.Project.RootPath,
                capture.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            var thumbnailPath = Path.Combine(
                workspace.Project.RootPath,
                capture.ThumbnailPath.Replace('/', Path.DirectorySeparatorChar));
            Assert.False(File.Exists(originalPath));
            Assert.False(File.Exists(thumbnailPath));
            Assert.Empty(await ListCapturesAsync(workspace, session.Id, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task HonorsCancellationBeforeOpeningTheProjectDatabase()
    {
        var workspace = await CreateWorkspaceAsync(CancellationToken.None);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, "Cancelled", CancellationToken.None);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(CancellationToken.None);
            var staged = await StageCaptureAsync(workspace, session.Id, Guid.NewGuid(), image, CancellationToken.None);
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => new CaptureCommitService().CommitAsync(
                    workspace.Project,
                    session,
                    staged,
                    image,
                    DateTimeOffset.UtcNow,
                    cancellationToken: cancellation.Token));

            Assert.Empty(await ListCapturesAsync(workspace, session.Id, CancellationToken.None));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task CaptureCommittedObserverFailureDoesNotFailOrUndoCommittedCapture()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, "Notification observer", cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var staged = await StageCaptureAsync(workspace, session.Id, Guid.NewGuid(), image, cancellationToken);
            var service = new CaptureCommitService();
            var laterObserverWasCalled = false;

            service.CaptureCommitted += _ => throw new InvalidOperationException("Observer failure fixture.");
            service.CaptureCommitted += _ => laterObserverWasCalled = true;

            var committed = await service.CommitAsync(
                workspace.Project,
                session,
                staged,
                image,
                DateTimeOffset.UtcNow,
                cancellationToken: cancellationToken);

            Assert.True(laterObserverWasCalled);
            Assert.Equal(1, committed.Sequence);
            var stored = Assert.Single(await ListCapturesAsync(
                workspace,
                session.Id,
                cancellationToken));
            AssertCaptureEqual(committed, stored);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    private static async Task<CaptureItem> CommitOneAsync(
        ProjectWorkspace workspace,
        CaptureCommitService service,
        Session session,
        LosslessCaptureImage image,
        CancellationToken cancellationToken)
    {
        var staged = await StageCaptureAsync(workspace, session.Id, Guid.NewGuid(), image, cancellationToken);
        return await service.CommitAsync(
            workspace.Project,
            session,
            staged,
            image,
            DateTimeOffset.UtcNow,
            cancellationToken: cancellationToken);
    }

    private static async Task<StagedCaptureFile> StageCaptureAsync(
        ProjectWorkspace workspace,
        Guid sessionId,
        Guid captureId,
        LosslessCaptureImage image,
        CancellationToken cancellationToken)
    {
        return await new CaptureFileStager(workspace.Project.RootPath)
            .StageAsync(sessionId, captureId, image, cancellationToken);
    }

    private static async Task<Session> CreateSessionAsync(
        ProjectWorkspace workspace,
        string name,
        CancellationToken cancellationToken)
    {
        return await new SessionCreationService().CreateAsync(
            workspace.Project,
            name,
            cancellationToken);
    }

    private static async Task<Session> CreateCapturingSessionAsync(
        ProjectWorkspace workspace,
        string name,
        CancellationToken cancellationToken)
    {
        var ready = await CreateSessionAsync(workspace, name, cancellationToken);
        return await new SessionLifecycleService().TransitionAsync(
            workspace.Project,
            ready,
            SessionState.Capturing,
            cancellationToken);
    }

    private static async Task<CaptureItem> LoadCaptureAsync(
        ProjectWorkspace workspace,
        Guid captureId,
        CancellationToken cancellationToken)
    {
        await using var connection = await OpenWritableConnectionAsync(workspace.DatabasePath, cancellationToken);
        var capture = await new CaptureRepository(connection).GetByIdAsync(captureId, cancellationToken);
        return Assert.IsType<CaptureItem>(capture);
    }

    private static async Task<IReadOnlyList<CaptureItem>> ListCapturesAsync(
        ProjectWorkspace workspace,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        await using var connection = await OpenWritableConnectionAsync(workspace.DatabasePath, cancellationToken);
        return await new CaptureRepository(connection).ListBySessionIdAsync(sessionId, cancellationToken);
    }

    private static async Task<ProjectWorkspace> CreateWorkspaceAsync(CancellationToken cancellationToken)
    {
        var workspacePath = Path.Combine(
            Path.GetTempPath(),
            $"ShotBinder-Capture-Commit-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workspacePath);

        var projectRootPath = Path.Combine(workspacePath, "Project");
        var project = await new ProjectCreationService().CreateAsync(
            "Capture commit test",
            projectRootPath,
            cancellationToken);

        return new ProjectWorkspace(
            workspacePath,
            project,
            Path.Combine(projectRootPath, ".shotbinder", "project.db"));
    }

    private static async Task<SqliteConnection> OpenWritableConnectionAsync(
        string databasePath,
        CancellationToken cancellationToken)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWrite,
            ForeignKeys = true,
            Pooling = false,
        }.ToString();
        var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static void AssertCaptureEqual(CaptureItem expected, CaptureItem actual)
    {
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal(expected.SessionId, actual.SessionId);
        Assert.Equal(expected.Sequence, actual.Sequence);
        Assert.Equal(expected.CapturedUtc, actual.CapturedUtc);
        Assert.Equal(expected.CaptureMethod, actual.CaptureMethod);
        Assert.Equal(expected.RelativePath, actual.RelativePath);
        Assert.Equal(expected.ThumbnailPath, actual.ThumbnailPath);
        Assert.Equal(expected.Width, actual.Width);
        Assert.Equal(expected.Height, actual.Height);
        Assert.Equal(expected.ByteSize, actual.ByteSize);
        Assert.Equal(expected.MimeType, actual.MimeType);
        Assert.Equal(expected.Hash, actual.Hash);
        Assert.Equal(expected.SourceAppName, actual.SourceAppName);
    }

    private static void DeleteTemporaryDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private sealed record ProjectWorkspace(
        string WorkspacePath,
        Project Project,
        string DatabasePath);
}
