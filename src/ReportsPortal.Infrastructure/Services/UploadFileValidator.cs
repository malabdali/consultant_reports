using System.Text;
using Microsoft.Extensions.Options;
using ReportsPortal.Core.Interfaces;
using ReportsPortal.Core.Options;

namespace ReportsPortal.Infrastructure.Services;

public class UploadFileValidator(IOptions<UploadOptions> options) : IFileValidator
{
    private static readonly string[] AllowedExtensions = [".html", ".htm", ".pdf", ".mhtml", ".mht"];

    public FileValidationResult Validate(string fileName, long sizeBytes, Stream content)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return new FileValidationResult(false, "InvalidExtension", null, null);

        if (sizeBytes <= 0)
            return new FileValidationResult(false, "EmptyFile", null, null);

        if (sizeBytes > options.Value.MaxFileSizeBytes)
            return new FileValidationResult(false, "FileTooLarge", null, null);

        var header = new byte[1024];
        var read = content.Read(header, 0, header.Length);
        if (content.CanSeek) content.Seek(0, SeekOrigin.Begin);
        if (read == 0)
            return new FileValidationResult(false, "EmptyFile", null, null);

        if (extension == ".pdf")
        {
            // PDFs must start with %PDF-
            if (read < 5 || header[0] != 0x25 || header[1] != 0x50 || header[2] != 0x44 || header[3] != 0x46 || header[4] != 0x2D)
                return new FileValidationResult(false, "ContentMismatch", null, null);
            return new FileValidationResult(true, null, ".pdf", "application/pdf");
        }

        // HTML/MHTML: must not be binary.
        if (header.Take(read).Any(b => b == 0))
            return new FileValidationResult(false, "ContentMismatch", null, null);

        var text = Encoding.UTF8.GetString(header, 0, read).TrimStart('\uFEFF', ' ', '\t', '\r', '\n');

        if (extension is ".mhtml" or ".mht")
        {
            // MHTML is a MIME message: expect RFC 822 headers near the top.
            if (!text.Contains("MIME-Version", StringComparison.OrdinalIgnoreCase) &&
                !text.Contains("Content-Type:", StringComparison.OrdinalIgnoreCase))
                return new FileValidationResult(false, "ContentMismatch", null, null);
            return new FileValidationResult(true, null, extension, "message/rfc822");
        }

        if (!text.StartsWith('<'))
            return new FileValidationResult(false, "ContentMismatch", null, null);

        return new FileValidationResult(true, null, extension, "text/html");
    }
}
