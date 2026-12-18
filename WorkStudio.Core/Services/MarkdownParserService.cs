using System.Text;
using System.Text.RegularExpressions;
using WorkStudio.Core.Models;

namespace WorkStudio.Core.Services;

public sealed partial class MarkdownParserService
{
    public DocumentModel Parse(string text)
    {
        var document = new DocumentModel
        {
            NewLine = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n"
                : text.Contains('\n') ? "\n" : text.Contains('\r') ? "\r" : Environment.NewLine
        };
        var preamble = new StringBuilder();
        var body = preamble;
        H1Section? h1 = null;
        H2Section? h2 = null;
        char fenceCharacter = '\0';
        int fenceLength = 0;
        bool firstLine = true;
        bool frontMatter = false;

        void Flush()
        {
            if (h2 is not null) h2.Body = body.ToString();
            else if (h1 is not null) h1.Introduction = body.ToString();
            else document.Preamble = body.ToString();
            body = new StringBuilder();
        }

        foreach (var line in Lines(text))
        {
            string content = line.TrimEnd('\r', '\n');
            if (firstLine)
            {
                frontMatter = content == "---";
                firstLine = false;
                if (frontMatter)
                {
                    body.Append(line);
                    continue;
                }
            }
            if (frontMatter)
            {
                body.Append(line);
                if (content is "---" or "...") frontMatter = false;
                continue;
            }
            var fence = FenceRegex().Match(content);
            if (fence.Success)
            {
                string marker = fence.Groups[1].Value;
                string rest = fence.Groups[2].Value;
                if (fenceCharacter == '\0' && (marker[0] != '`' || !rest.Contains('`')))
                {
                    fenceCharacter = marker[0];
                    fenceLength = marker.Length;
                }
                else if (fenceCharacter == marker[0] && marker.Length >= fenceLength &&
                         string.IsNullOrWhiteSpace(rest))
                {
                    fenceCharacter = '\0';
                }
                body.Append(line);
                continue;
            }

            var heading = fenceCharacter == '\0' ? HeadingRegex().Match(content) : Match.Empty;
            if (heading.Success && (heading.Groups[1].Length == 1 || h1 is not null))
            {
                Flush();
                string title = heading.Groups[2].Value.Trim();
                if (heading.Groups[1].Length == 1)
                {
                    h1 = new H1Section { Title = title, Header = line };
                    h2 = null;
                    document.Sections.Add(h1);
                }
                else
                {
                    h2 = new H2Section { Title = title, Header = line };
                    h1!.Sections.Add(h2);
                }
            }
            else
            {
                body.Append(line);
            }
        }
        Flush();
        return document;
    }

    public string Serialize(DocumentModel document)
    {
        var result = new StringBuilder(document.Preamble);
        foreach (var h1 in document.Sections)
        {
            AppendHeader(result, h1.Header, document.NewLine);
            AppendContent(result, h1.Introduction, document.NewLine);
            foreach (var h2 in h1.Sections)
            {
                AppendHeader(result, h2.Header, document.NewLine);
                AppendContent(result, h2.Body, document.NewLine);
            }
        }
        return result.ToString();
    }

    private static void AppendHeader(StringBuilder result, string header, string newline)
    {
        if (result.Length > 0 && result[^1] is not '\n' and not '\r')
            result.Append(newline);
        result.Append(header);
    }

    private static void AppendContent(StringBuilder result, string content, string newline)
    {
        if (content.Length > 0 && result.Length > 0 && result[^1] is not '\n' and not '\r')
            result.Append(newline);
        result.Append(content);
    }

    private static IEnumerable<string> Lines(string text)
    {
        int start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] is not ('\r' or '\n')) continue;
            if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
            yield return text[start..(i + 1)];
            start = i + 1;
        }
        if (start < text.Length) yield return text[start..];
    }

    [GeneratedRegex(@"^ {0,3}(`{3,}|~{3,})(.*)$")]
    private static partial Regex FenceRegex();

    [GeneratedRegex(@"^ {0,3}(#{1,2})[ \t]+(.*)$")]
    private static partial Regex HeadingRegex();
}
