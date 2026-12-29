using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;

namespace ShotBinder.Infrastructure.Diagnostics;

/// <summary>
/// Writes low-volume application diagnostics to bounded local log files.
/// </summary>
public sealed class ShotBinderFileLoggerProvider : ILoggerProvider
{
    private const string FilePrefix = "shotbinder-";
    private static readonly UTF8Encoding Utf8WithoutBom = new(false);

    private readonly ConcurrentDictionary<string, FileLogger> _loggers =
        new(StringComparer.Ordinal);
    private readonly object _writeLock = new();
    private readonly string _directoryPath;
    private readonly int _retentionDays;
    private readonly long _maximumFileSizeBytes;
    private readonly int _maximumFilesPerDay;

    private DateOnly? _lastCleanupDate;
    private bool _disposed;

    public ShotBinderFileLoggerProvider(
        string directoryPath,
        int retentionDays = 7,
        long maximumFileSizeBytes = 1_048_576,
        int maximumFilesPerDay = 3)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);

        if (retentionDays < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(retentionDays));
        }

        if (maximumFileSizeBytes < 256)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumFileSizeBytes));
        }

        if (maximumFilesPerDay < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumFilesPerDay));
        }

        _directoryPath = Path.GetFullPath(directoryPath);
        _retentionDays = retentionDays;
        _maximumFileSizeBytes = maximumFileSizeBytes;
        _maximumFilesPerDay = maximumFilesPerDay;
    }

    public ILogger CreateLogger(string categoryName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(categoryName);
        ObjectDisposedException.ThrowIf(_disposed, this);

        return _loggers.GetOrAdd(
            categoryName,
            category => new FileLogger(this, category));
    }

    public void Dispose()
    {
        lock (_writeLock)
        {
            _disposed = true;
            _loggers.Clear();
        }
    }

    private bool IsEnabled(LogLevel logLevel)
    {
        lock (_writeLock)
        {
            return !_disposed && logLevel != LogLevel.None;
        }
    }

    private void Write(
        string category,
        LogLevel logLevel,
        EventId eventId,
        string message,
        Exception? exception)
    {
        var timestamp = DateTimeOffset.UtcNow;
        var entry = FormatEntry(timestamp, category, logLevel, eventId, message, exception);
        var entryBytes = Utf8WithoutBom.GetByteCount(entry);

        lock (_writeLock)
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(_directoryPath);
                CleanupExpiredFiles(timestamp);

                var logPath = FindWritableLogPath(timestamp, entryBytes);
                if (logPath is null)
                {
                    Debug.WriteLine("ShotBinder diagnostics log reached its daily size limit.");
                    return;
                }

                using var stream = new FileStream(
                    logPath,
                    FileMode.Append,
                    FileAccess.Write,
                    FileShare.ReadWrite);
                using var writer = new StreamWriter(stream, Utf8WithoutBom);
                writer.Write(entry);
                writer.Flush();
            }
            catch (Exception exceptionFromLogging)
            {
                // Diagnostics must never bring down the application.
                Debug.WriteLine($"ShotBinder could not write its diagnostics log: {exceptionFromLogging}");
            }
        }
    }

    private void CleanupExpiredFiles(DateTimeOffset timestamp)
    {
        var currentDate = DateOnly.FromDateTime(timestamp.UtcDateTime);
        if (_lastCleanupDate == currentDate)
        {
            return;
        }

        var cutoff = timestamp.UtcDateTime.AddDays(-_retentionDays);
        foreach (var path in Directory.EnumerateFiles(
                     _directoryPath,
                     $"{FilePrefix}*.log",
                     SearchOption.TopDirectoryOnly))
        {
            try
            {
                if (File.GetLastWriteTimeUtc(path) < cutoff)
                {
                    File.Delete(path);
                }
            }
            catch (Exception cleanupException) when (
                cleanupException is IOException
                    or UnauthorizedAccessException
                    or ArgumentException
                    or NotSupportedException)
            {
                Debug.WriteLine($"ShotBinder could not clean an expired log file: {cleanupException}");
            }
        }

        _lastCleanupDate = currentDate;
    }

    private string? FindWritableLogPath(DateTimeOffset timestamp, int entryBytes)
    {
        if (entryBytes > _maximumFileSizeBytes)
        {
            Debug.WriteLine("ShotBinder skipped a diagnostics entry larger than the configured file limit.");
            return null;
        }

        var date = timestamp.UtcDateTime.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        for (var index = 0; index < _maximumFilesPerDay; index++)
        {
            var suffix = index == 0 ? string.Empty : $"-{index}";
            var path = Path.Combine(_directoryPath, $"{FilePrefix}{date}{suffix}.log");
            var currentSize = File.Exists(path) ? new FileInfo(path).Length : 0;

            if (currentSize + entryBytes <= _maximumFileSizeBytes)
            {
                return path;
            }
        }

        return null;
    }

    private static string FormatEntry(
        DateTimeOffset timestamp,
        string category,
        LogLevel logLevel,
        EventId eventId,
        string message,
        Exception? exception)
    {
        var builder = new StringBuilder()
            .Append(timestamp.ToString("O", CultureInfo.InvariantCulture))
            .Append(" [")
            .Append(logLevel)
            .Append("] [")
            .Append(category)
            .Append("] EventId=")
            .Append(eventId.Id.ToString(CultureInfo.InvariantCulture));

        if (!string.IsNullOrWhiteSpace(eventId.Name))
        {
            builder.Append(" (").Append(eventId.Name).Append(')');
        }

        builder.Append(": ").AppendLine(message);

        if (exception is not null)
        {
            builder.AppendLine(exception.ToString());
        }

        return builder.ToString();
    }

    private sealed class FileLogger(
        ShotBinderFileLoggerProvider owner,
        string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => owner.IsEnabled(logLevel);

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            if (!IsEnabled(logLevel))
            {
                return;
            }

            try
            {
                owner.Write(category, logLevel, eventId, formatter(state, exception), exception);
            }
            catch (Exception formattingException)
            {
                // A faulty formatter must not interfere with the application either.
                Debug.WriteLine($"ShotBinder could not format a diagnostics entry: {formattingException}");
            }
        }
    }
}
