namespace ShotBinder.Infrastructure.Diagnostics;

/// <summary>
/// Creates privacy-conscious exception details for local diagnostics.
/// </summary>
public static class ExceptionDiagnosticFormatter
{
    /// <summary>
    /// Formats exception type names and the outer stack trace without exception
    /// messages or Data values, which may contain user-provided content.
    /// </summary>
    public static string Format(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var exceptionTypes = new List<string>();
        AppendExceptionTypes(exception, exceptionTypes);

        var stackTrace = exception.StackTrace ?? "(unavailable)";
        return $"ExceptionTypes={string.Join(" -> ", exceptionTypes)}; StackTrace={stackTrace}";
    }

    private static void AppendExceptionTypes(Exception exception, List<string> exceptionTypes)
    {
        exceptionTypes.Add(exception.GetType().FullName ?? exception.GetType().Name);

        if (exception is AggregateException aggregateException)
        {
            foreach (var innerException in aggregateException.Flatten().InnerExceptions)
            {
                AppendExceptionTypes(innerException, exceptionTypes);
            }

            return;
        }

        if (exception.InnerException is { } inner)
        {
            AppendExceptionTypes(inner, exceptionTypes);
        }
    }
}
