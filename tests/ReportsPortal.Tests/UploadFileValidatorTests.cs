using System.Text;
using Microsoft.Extensions.Options;
using ReportsPortal.Core.Options;
using ReportsPortal.Infrastructure.Services;
using Xunit;

namespace ReportsPortal.Tests;

public class UploadFileValidatorTests
{
    private static UploadFileValidator MakeValidator(int maxMb = 50) =>
        new(Microsoft.Extensions.Options.Options.Create(new UploadOptions { MaxFileSizeMb = maxMb }));

    private static MemoryStream Stream(string content) => new(Encoding.UTF8.GetBytes(content));
    private static MemoryStream Stream(byte[] content) => new(content);

    [Theory]
    [InlineData("report.exe")]
    [InlineData("report.pdf.exe")]
    [InlineData("report.svg")]
    [InlineData("report")]
    public void Rejects_disallowed_extensions(string fileName)
    {
        var result = MakeValidator().Validate(fileName, 100, Stream("<html></html>"));
        Assert.False(result.IsValid);
        Assert.Equal("InvalidExtension", result.Error);
    }

    [Theory]
    [InlineData("report.html")]
    [InlineData("report.htm")]
    [InlineData("REPORT.HTML")]
    public void Accepts_html_that_looks_like_markup(string fileName)
    {
        var html = "<!DOCTYPE html><html><body><script>draw()</script></body></html>";
        var result = MakeValidator().Validate(fileName, html.Length, Stream(html));
        Assert.True(result.IsValid);
        Assert.Equal("text/html", result.ContentType);
    }

    [Theory]
    [InlineData("page.mhtml")]
    [InlineData("page.mht")]
    public void Accepts_mhtml_with_mime_headers(string fileName)
    {
        var mhtml = "From: <Saved by Blink>\r\nMIME-Version: 1.0\r\nContent-Type: multipart/related; boundary=\"x\"\r\n";
        var result = MakeValidator().Validate(fileName, mhtml.Length, Stream(mhtml));
        Assert.True(result.IsValid);
        Assert.Equal("message/rfc822", result.ContentType);
    }

    [Fact]
    public void Rejects_mhtml_without_mime_headers()
    {
        var result = MakeValidator().Validate("fake.mhtml", 20, Stream("<html>plain</html>"));
        Assert.False(result.IsValid);
        Assert.Equal("ContentMismatch", result.Error);
    }

    [Fact]
    public void Accepts_pdf_with_correct_magic_bytes()
    {
        var pdf = Encoding.ASCII.GetBytes("%PDF-1.7 rest-of-file");
        var result = MakeValidator().Validate("report.pdf", pdf.Length, Stream(pdf));
        Assert.True(result.IsValid);
        Assert.Equal("application/pdf", result.ContentType);
    }

    [Fact]
    public void Rejects_pdf_extension_with_non_pdf_content()
    {
        var result = MakeValidator().Validate("fake.pdf", 20, Stream("<html>not a pdf</html>"));
        Assert.False(result.IsValid);
        Assert.Equal("ContentMismatch", result.Error);
    }

    [Fact]
    public void Rejects_html_extension_with_binary_content()
    {
        var binary = new byte[] { 0x4D, 0x5A, 0x00, 0x01, 0x02 }; // PE header + NULs
        var result = MakeValidator().Validate("evil.html", binary.Length, Stream(binary));
        Assert.False(result.IsValid);
        Assert.Equal("ContentMismatch", result.Error);
    }

    [Fact]
    public void Rejects_file_over_configured_limit()
    {
        var result = MakeValidator(maxMb: 1).Validate("big.html", 2L * 1024 * 1024, Stream("<html></html>"));
        Assert.False(result.IsValid);
        Assert.Equal("FileTooLarge", result.Error);
    }

    [Fact]
    public void Rejects_empty_file()
    {
        var result = MakeValidator().Validate("empty.html", 0, Stream(Array.Empty<byte>()));
        Assert.False(result.IsValid);
        Assert.Equal("EmptyFile", result.Error);
    }

    [Fact]
    public void Resets_stream_position_after_validation()
    {
        var stream = Stream("<html>chart</html>");
        MakeValidator().Validate("a.html", stream.Length, stream);
        Assert.Equal(0, stream.Position);
    }
}
