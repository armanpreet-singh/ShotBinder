using ShotBinder.Infrastructure.Diagnostics;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ExceptionDiagnosticFormatterTests
{
    [Fact]
    public void IncludesExceptionTypesButOmitsMessagesAndData()
    {
        var innerException = new ArgumentException("private project name");
        var exception = new InvalidOperationException("clipboard payload details", innerException);
        exception.Data["SensitiveValue"] = "screenshot contents";

        var formatted = ExceptionDiagnosticFormatter.Format(exception);

        Assert.Contains("System.InvalidOperationException", formatted);
        Assert.Contains("System.ArgumentException", formatted);
        Assert.Contains("StackTrace=(unavailable)", formatted);
        Assert.DoesNotContain("private project name", formatted);
        Assert.DoesNotContain("clipboard payload details", formatted);
        Assert.DoesNotContain("screenshot contents", formatted);
    }

    [Fact]
    public void IncludesNestedTypesFromAggregateExceptions()
    {
        var exception = new AggregateException(
            new InvalidOperationException("first failure"),
            new IOException("second failure"));

        var formatted = ExceptionDiagnosticFormatter.Format(exception);

        Assert.Contains("System.AggregateException", formatted);
        Assert.Contains("System.InvalidOperationException", formatted);
        Assert.Contains("System.IO.IOException", formatted);
        Assert.DoesNotContain("first failure", formatted);
        Assert.DoesNotContain("second failure", formatted);
    }
}
