namespace ReportsPortal.Core.Interfaces;

public interface IMhtmlConverter
{
    /// <summary>
    /// Converts an MHTML (MIME HTML web archive) stream into a single self-contained
    /// HTML document with its resources inlined as data: URIs.
    /// </summary>
    string ConvertToHtml(Stream mhtml);
}
