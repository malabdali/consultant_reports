using MimeKit;
using ReportsPortal.Core.Interfaces;

namespace ReportsPortal.Infrastructure.Services;

/// <summary>
/// Converts MHTML web archives (as saved by Chrome/Edge "Save as single file")
/// into self-contained HTML: the root HTML part is extracted and every other part
/// (images, stylesheets, fonts…) is inlined as a data: URI wherever its
/// Content-Location or Content-ID is referenced.
/// </summary>
public class MhtmlConverter : IMhtmlConverter
{
    public string ConvertToHtml(Stream mhtml)
    {
        var message = MimeMessage.Load(mhtml);
        var parts = message.BodyParts.OfType<MimePart>().ToList();

        var htmlPart = parts.OfType<TextPart>().FirstOrDefault(p => p.ContentType.IsMimeType("text", "html"))
            ?? throw new InvalidDataException("The MHTML archive contains no HTML document.");

        var html = htmlPart.Text;

        foreach (var part in parts)
        {
            if (ReferenceEquals(part, htmlPart) || part.Content is null) continue;

            using var buffer = new MemoryStream();
            part.Content.DecodeTo(buffer);
            var dataUri = $"data:{part.ContentType.MimeType};base64,{Convert.ToBase64String(buffer.ToArray())}";

            var location = part.ContentLocation?.ToString();
            if (!string.IsNullOrEmpty(location))
                html = html.Replace(location, dataUri, StringComparison.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(part.ContentId))
                html = html.Replace("cid:" + part.ContentId, dataUri, StringComparison.OrdinalIgnoreCase);
        }

        return html;
    }
}
