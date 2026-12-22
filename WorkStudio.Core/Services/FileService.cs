using System.Text;
using WorkStudio.Core.Models;

namespace WorkStudio.Core.Services;

public sealed class FileService(MarkdownParserService parser)
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public async Task<DocumentModel> OpenAsync(string path)
    {
        byte[] bytes = await File.ReadAllBytesAsync(path);
        bool bom = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble);
        string text = StrictUtf8.GetString(bytes, bom ? Encoding.UTF8.Preamble.Length : 0,
            bytes.Length - (bom ? Encoding.UTF8.Preamble.Length : 0));
        var document = parser.Parse(text);
        document.HasUtf8Bom = bom;
        return document;
    }

    public async Task SaveAsync(string path, DocumentModel document)
    {
        byte[] content = StrictUtf8.GetBytes(parser.FormatForSave(document));
        string fullPath = Path.GetFullPath(path);
        string temporaryPath = Path.Combine(Path.GetDirectoryName(fullPath)!,
            $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 4096, useAsync: true))
            {
                if (document.HasUtf8Bom) await stream.WriteAsync(Encoding.UTF8.Preamble.ToArray());
                await stream.WriteAsync(content);
                await stream.FlushAsync();
            }
            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }
}
