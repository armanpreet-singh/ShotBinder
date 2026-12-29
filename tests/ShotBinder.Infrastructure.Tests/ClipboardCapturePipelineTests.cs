using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Capture;
using ShotBinder.Infrastructure.Projects;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ClipboardCapturePipelineTests
{
    private const uint ClipboardUpdateMessage = 0x031D;

    [Fact]
    public async Task ProcessesTwentyClipboardUpdatesIntoTwentyVerifiedCaptureRecords()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await Task.Run(
            () => RunTwentyScreenshotProof(cancellationToken),
            cancellationToken);
    }

    private static void RunTwentyScreenshotProof(CancellationToken cancellationToken)
    {
        var workspace = CreateWorkspaceAsync(cancellationToken).GetAwaiter().GetResult();
        ClipboardCapturePipeline? pipeline = null;
        FakeClipboardDataApi? clipboardApi = null;

        try
        {
            var ready = new SessionCreationService().CreateAsync(
                workspace.Project,
                "Twenty screenshot proof",
                cancellationToken).GetAwaiter().GetResult();
            var capturing = new SessionLifecycleService().TransitionAsync(
                workspace.Project,
                ready,
                SessionState.Capturing,
                cancellationToken).GetAwaiter().GetResult();
            var initialPngBytes = ClipboardImagePngConverterTests.CreateDistinctPngBytesAsync(
                0,
                cancellationToken).GetAwaiter().GetResult();

            clipboardApi = new FakeClipboardDataApi(initialPngBytes)
            {
                ClipboardOwnerProcessId = 123,
                ClipboardOwnerProcessName = "Clipboard integration test",
            };
            var listenerHost = new ClipboardListenerHost();
            pipeline = new ClipboardCapturePipeline(
                workspace.Project,
                capturing,
                new CaptureCommitService(),
                listenerHost,
                clipboardApi,
                queueCapacity: 2);

            using var committedSignal = new SemaphoreSlim(0);
            var committedCaptures = new ConcurrentQueue<CaptureItem>();
            var failures = new ConcurrentQueue<Exception>();
            pipeline.CaptureCommitted += (_, args) =>
            {
                committedCaptures.Enqueue(args.Capture);
                committedSignal.Release();
            };
            pipeline.CaptureFailed += (_, args) => failures.Enqueue(args.Exception);

            Assert.True(pipeline.IsListening);
            var expectedPngBySequence = new Dictionary<int, byte[]>();
            for (var index = 0; index < 20; index++)
            {
                var pngBytes = ClipboardImagePngConverterTests.CreateDistinctPngBytesAsync(
                    index + 1,
                    cancellationToken).GetAwaiter().GetResult();
                expectedPngBySequence.Add(index + 1, pngBytes);
                clipboardApi.SetClipboardImage(pngBytes);
                clipboardApi.ClipboardOwnerProcessId = index == 18 ? null : 123;
                clipboardApi.ThrowOnProcessDisplayNameLookup = index == 19;
                clipboardApi.AdvanceSequenceNumber();
                SendClipboardUpdate(listenerHost);
                Assert.True(
                    committedSignal.Wait(TimeSpan.FromSeconds(10), cancellationToken),
                    $"Clipboard capture {index + 1} was not committed within the test window.");
                Assert.True(
                    committedCaptures.TryDequeue(out var committed),
                    "The capture commit signal was raised without capture metadata.");
                Assert.Equal(index + 1, committed.Sequence);
                Assert.Equal("Clipboard", committed.CaptureMethod);
                Assert.Equal(
                    index >= 18 ? "Unknown" : "Clipboard integration test",
                    committed.SourceAppName);

                // A second notification for the same clipboard sequence must not create a
                // second capture record, even when the pipeline is otherwise idle.
                SendClipboardUpdate(listenerHost);
                Assert.False(
                    committedSignal.Wait(TimeSpan.FromMilliseconds(100), cancellationToken),
                    "A repeated notification for the same clipboard sequence created a duplicate capture.");
            }

            Assert.Empty(failures);

            var storedCaptures = ListCapturesAsync(
                workspace.DatabasePath,
                capturing.Id,
                cancellationToken).GetAwaiter().GetResult();
            Assert.Equal(20, storedCaptures.Count);
            Assert.Equal(
                Enumerable.Range(1, 20),
                storedCaptures.Select(capture => capture.Sequence));

            foreach (var capture in storedCaptures)
            {
                var originalPath = Path.Combine(
                    workspace.Project.RootPath,
                    capture.RelativePath.Replace('/', Path.DirectorySeparatorChar));
                Assert.True(File.Exists(originalPath));
                Assert.Equal(expectedPngBySequence[capture.Sequence], File.ReadAllBytes(originalPath));
                Assert.StartsWith("sha256:", capture.Hash, StringComparison.Ordinal);
                Assert.Equal(
                    capture.Sequence >= 19 ? "Unknown" : "Clipboard integration test",
                    capture.SourceAppName);
            }
        }
        finally
        {
            if (pipeline is not null)
            {
                pipeline.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }

            clipboardApi?.Dispose();
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    private static void SendClipboardUpdate(ClipboardListenerHost host)
    {
        var result = NativeMethods.SendMessageW(
            host.WindowHandle,
            ClipboardUpdateMessage,
            nint.Zero,
            nint.Zero);
        Assert.Equal(nint.Zero, result);
    }

    private static ProjectWorkspace CreateWorkspaceAsyncResult(Project project, string workspacePath)
    {
        return new ProjectWorkspace(
            workspacePath,
            project,
            Path.Combine(project.RootPath, ".shotbinder", "project.db"));
    }

    private static async Task<ProjectWorkspace> CreateWorkspaceAsync(CancellationToken cancellationToken)
    {
        var workspacePath = Path.Combine(
            Path.GetTempPath(),
            $"ShotBinder-Clipboard-Pipeline-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workspacePath);

        var project = await new ProjectCreationService().CreateAsync(
            "Clipboard pipeline test",
            Path.Combine(workspacePath, "Project"),
            cancellationToken);
        return CreateWorkspaceAsyncResult(project, workspacePath);
    }

    private static async Task<IReadOnlyList<CaptureItem>> ListCapturesAsync(
        string databasePath,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly,
            ForeignKeys = true,
            Pooling = false,
        }.ToString();
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        return await new CaptureRepository(connection).ListBySessionIdAsync(
            sessionId,
            cancellationToken);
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

    private sealed class FakeClipboardDataApi : IClipboardDataApi, IDisposable
    {
        private const uint RegisteredPngFormatId = 0xC123;
        private readonly Dictionary<nint, nint> _lockedPointers = [];
        private byte[] _pngBytes;
        private uint _sequenceNumber = 1;

        public FakeClipboardDataApi(byte[] pngBytes)
        {
            _pngBytes = pngBytes ?? throw new ArgumentNullException(nameof(pngBytes));
        }

        public bool Registering { get; private set; }

        public void SetClipboardImage(byte[] pngBytes)
        {
            _pngBytes = pngBytes ?? throw new ArgumentNullException(nameof(pngBytes));
        }

        public void AdvanceSequenceNumber()
        {
            _sequenceNumber++;
        }

        public uint? ClipboardOwnerProcessId { get; set; }

        public string? ClipboardOwnerProcessName { get; set; }

        public bool ThrowOnProcessDisplayNameLookup { get; set; }

        public uint GetClipboardSequenceNumber()
        {
            Assert.True(Registering);
            return _sequenceNumber;
        }

        public uint? GetClipboardOwnerProcessId()
        {
            Assert.True(Registering);
            return ClipboardOwnerProcessId;
        }

        public string? GetProcessDisplayName(uint processId)
        {
            Assert.False(Registering);
            Assert.Equal(ClipboardOwnerProcessId, processId);
            if (ThrowOnProcessDisplayNameLookup)
            {
                throw new InvalidOperationException("Simulated process display name lookup failure.");
            }

            return ClipboardOwnerProcessName;
        }

        public uint RegisterClipboardFormat(string formatName)
        {
            Assert.Equal(ClipboardImageFormatDetector.PngClipboardFormatName, formatName);
            return RegisteredPngFormatId;
        }

        public bool IsClipboardFormatAvailable(uint formatId)
        {
            return Registering && formatId == RegisteredPngFormatId;
        }

        public bool OpenClipboard(nint ownerWindow)
        {
            Registering = true;
            return true;
        }

        public void CloseClipboard()
        {
            Registering = false;
        }

        public nint GetClipboardData(uint formatId)
        {
            return Registering && formatId == RegisteredPngFormatId
                ? (nint)RegisteredPngFormatId
                : nint.Zero;
        }

        public nuint GetGlobalSize(nint memoryHandle)
        {
            Assert.Equal((nint)RegisteredPngFormatId, memoryHandle);
            return (nuint)_pngBytes.Length;
        }

        public nint LockGlobalMemory(nint memoryHandle)
        {
            Assert.Equal((nint)RegisteredPngFormatId, memoryHandle);
            var pointer = Marshal.AllocHGlobal(_pngBytes.Length);
            Marshal.Copy(_pngBytes, 0, pointer, _pngBytes.Length);
            _lockedPointers[memoryHandle] = pointer;
            return pointer;
        }

        public void UnlockGlobalMemory(nint memoryHandle)
        {
            if (_lockedPointers.Remove(memoryHandle, out var pointer))
            {
                Marshal.FreeHGlobal(pointer);
            }
        }

        public byte[]? CopyBitmapToDib(nint bitmapHandle, long maximumBytes)
        {
            return null;
        }

        public void Dispose()
        {
            foreach (var pointer in _lockedPointers.Values)
            {
                Marshal.FreeHGlobal(pointer);
            }

            _lockedPointers.Clear();
        }
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true)]
        internal static extern nint SendMessageW(
            nint windowHandle,
            uint message,
            nint wParam,
            nint lParam);
    }
}
