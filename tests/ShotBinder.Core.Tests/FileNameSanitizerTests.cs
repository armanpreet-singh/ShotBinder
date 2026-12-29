using ShotBinder.Core.Files;
using ShotBinder.Core.Projects;
using Xunit;

namespace ShotBinder.Core.Tests;

public sealed class FileNameSanitizerTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ReturnsFallbackForNullOrWhitespace(string? fileName)
    {
        Assert.Equal("Untitled", FileNameSanitizer.Sanitize(fileName));
    }

    [Fact]
    public void ReplacesWindowsInvalidFilenameCharacters()
    {
        const string fileName = "a<b>c:d\"e/f\\g|h?i*j";
        Assert.Equal("a_b_c_d_e_f_g_h_i_j", FileNameSanitizer.Sanitize(fileName));
    }

    [Fact]
    public void ReplacesWindowsControlCharacters()
    {
        const string fileName = "first\u0001second\u001Fthird";
        Assert.Equal("first_second_third", FileNameSanitizer.Sanitize(fileName));
    }

    [Theory]
    [InlineData("  report.png  ", "report.png")]
    [InlineData("report.png...", "report.png")]
    [InlineData(" report .png ", "report .png")]
    public void TrimsLeadingSpacesAndTrailingSpacesOrPeriods(string fileName, string expected)
    {
        Assert.Equal(expected, FileNameSanitizer.Sanitize(fileName));
    }

    [Theory]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("...")]
    public void ReturnsFallbackWhenOnlyPeriodsRemain(string fileName)
    {
        Assert.Equal("Untitled", FileNameSanitizer.Sanitize(fileName));
    }

    [Fact]
    public void PreservesLeadingDotAndUnicodeCharacters()
    {
        const string fileName = ".résumé_日本語 🚀.png";
        Assert.Equal(fileName, FileNameSanitizer.Sanitize(fileName));
    }

    [Theory]
    [InlineData("CON", "_CON")]
    [InlineData("con.txt", "_con.txt")]
    [InlineData("PRN", "_PRN")]
    [InlineData("AUX.log", "_AUX.log")]
    [InlineData("NUL", "_NUL")]
    [InlineData("COM1", "_COM1")]
    [InlineData("COM9.txt", "_COM9.txt")]
    [InlineData("LPT1", "_LPT1")]
    [InlineData("LPT9.log", "_LPT9.log")]
    [InlineData("COM¹.txt", "_COM¹.txt")]
    [InlineData("COM²", "_COM²")]
    [InlineData("COM³.data", "_COM³.data")]
    [InlineData("LPT¹", "_LPT¹")]
    [InlineData("LPT².txt", "_LPT².txt")]
    [InlineData("LPT³", "_LPT³")]
    [InlineData("CON .txt", "_CON .txt")]
    public void PrefixesReservedWindowsDeviceNames(string fileName, string expected)
    {
        Assert.Equal(expected, FileNameSanitizer.Sanitize(fileName));
    }

    [Theory]
    [InlineData(@"C:\Temp\capture.png", "C__Temp_capture.png")]
    [InlineData("../capture.png", ".._capture.png")]
    [InlineData(@"..\capture.png", ".._capture.png")]
    public void TreatsPathLikeInputAsOneLeafName(string fileName, string expected)
    {
        Assert.Equal(expected, FileNameSanitizer.Sanitize(fileName));
    }

    [Fact]
    public void DoesNotModifyTheProjectDisplayName()
    {
        const string projectName = "Product: Research / Q4";
        var project = new Project(
            Guid.NewGuid(),
            projectName,
            DateTimeOffset.UtcNow,
            @"C:\Projects\Research",
            schemaVersion: 1);
        var exportFileName = FileNameSanitizer.Sanitize(string.Concat(project.Name, ".zip"));

        Assert.Equal(projectName, project.Name);
        Assert.Equal("Product_ Research _ Q4.zip", exportFileName);
    }

    [Fact]
    public void DoesNotApplyAnArbitraryUniversalLengthLimit()
    {
        var fileName = new string('a', 300);
        Assert.Equal(fileName, FileNameSanitizer.Sanitize(fileName));
    }
}
