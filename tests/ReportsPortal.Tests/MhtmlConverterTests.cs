using System.Text;
using ReportsPortal.Infrastructure.Services;
using Xunit;

namespace ReportsPortal.Tests;

public class MhtmlConverterTests
{
    private static MemoryStream Mhtml(string content) => new(Encoding.UTF8.GetBytes(content));

    private const string Sample =
        "From: <Saved by Blink>\r\n" +
        "MIME-Version: 1.0\r\n" +
        "Content-Type: multipart/related; type=\"text/html\"; boundary=\"----boundary----\"\r\n" +
        "\r\n" +
        "------boundary----\r\n" +
        "Content-Type: text/html; charset=utf-8\r\n" +
        "Content-Location: https://example.com/report.html\r\n" +
        "\r\n" +
        "<html><body><h1>Report</h1><img src=\"https://example.com/chart.png\"></body></html>\r\n" +
        "------boundary----\r\n" +
        "Content-Type: image/png\r\n" +
        "Content-Transfer-Encoding: base64\r\n" +
        "Content-Location: https://example.com/chart.png\r\n" +
        "\r\n" +
        "iVBORw0KGgo=\r\n" +
        "------boundary------\r\n";

    [Fact]
    public void Extracts_html_and_inlines_resources_as_data_uris()
    {
        var html = new MhtmlConverter().ConvertToHtml(Mhtml(Sample));
        Assert.Contains("<h1>Report</h1>", html);
        Assert.Contains("src=\"data:image/png;base64,iVBORw0KGgo=\"", html);
        Assert.DoesNotContain("https://example.com/chart.png", html);
    }

    [Fact]
    public void Throws_when_archive_has_no_html_part()
    {
        var noHtml =
            "MIME-Version: 1.0\r\n" +
            "Content-Type: image/png\r\n" +
            "Content-Transfer-Encoding: base64\r\n" +
            "\r\n" +
            "iVBORw0KGgo=\r\n";
        Assert.Throws<InvalidDataException>(() => new MhtmlConverter().ConvertToHtml(Mhtml(noHtml)));
    }
}
