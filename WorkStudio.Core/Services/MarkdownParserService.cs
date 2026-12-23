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
        H2Section? h2 = null;
        H3Section? h3 = null;
        bool h1Seen = false;
        bool h1Exists = ContainsH1(text);

        void Flush()
        {
            if (h3 is not null) h3.Body = body.ToString();
            else if (h2 is not null) h2.Introduction = body.ToString();
            else if (h1Seen) document.Introduction = body.ToString();
            else document.Preamble = body.ToString();
            body = new StringBuilder();
        }

        foreach (var (line, heading) in HeadingLines(text))
        {
            if (heading.Success)
            {
                string title = heading.Groups[2].Value.Trim();
                if (heading.Groups[1].Length == 1)
                {
                    if (!h1Seen)
                    {
                        Flush();
                        document.Title = title;
                        document.TitleHeader = line;
                        h1Seen = true;
                    }
                    else
                    {
                        body.Append(line);
                        continue;
                    }
                    h2 = null;
                    h3 = null;
                }
                else if (h1Seen || !h1Exists)
                {
                    Flush();
                    if (heading.Groups[1].Length == 2)
                    {
                        h2 = new H2Section { Title = title, Header = line };
                        h3 = null;
                        document.Sections.Add(h2);
                    }
                    else if (h2 is not null)
                    {
                        h3 = new H3Section { Title = title, Header = line };
                        h2.Sections.Add(h3);
                    }
                    else
                    {
                        body.Append(line);
                    }
                }
                else
                {
                    body.Append(line);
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
        if (document.TitleHeader.Length > 0)
        {
            AppendHeader(result, document.TitleHeader, document.NewLine);
            AppendContent(result, document.Introduction, document.NewLine);
        }
        foreach (var h2 in document.Sections)
        {
            AppendHeader(result, h2.Header, document.NewLine);
            AppendContent(result, h2.Introduction, document.NewLine);
            foreach (var h3 in h2.Sections)
            {
                AppendHeader(result, h3.Header, document.NewLine);
                AppendContent(result, h3.Body, document.NewLine);
            }
        }
        return result.ToString();
    }

    public string FormatForSave(DocumentModel document)
    {
        var lines = HeadingLines(Serialize(document)).ToList();
        var result = new StringBuilder();
        bool previousLineIsBlank = false;
        for (int i = 0; i < lines.Count; i++)
        {
            var (line, heading) = lines[i];
            if (!heading.Success)
            {
                result.Append(line);
                previousLineIsBlank = string.IsNullOrWhiteSpace(line);
                continue;
            }

            string newline = LineEnding(line, document.NewLine);
            if (heading.Groups[1].Length > 1 && !previousLineIsBlank)
                result.Append(i == 0 ? newline : LineEnding(lines[i - 1].Line, document.NewLine));
            result.Append(line);
            if (!line.EndsWith('\n') && !line.EndsWith('\r')) result.Append(newline);
            if (i + 1 < lines.Count && string.IsNullOrWhiteSpace(lines[i + 1].Line))
            {
                string blank = lines[++i].Line;
                result.Append(blank);
                if (!blank.EndsWith('\n') && !blank.EndsWith('\r')) result.Append(newline);
                while (i + 1 < lines.Count && string.IsNullOrWhiteSpace(lines[i + 1].Line)) i++;
            }
            else result.Append(newline);
            previousLineIsBlank = true;
        }

        if (result.Length > 0)
        {
            int trailingNewlines = 0;
            for (int i = result.Length - 1; i >= 0; i--)
            {
                if (result[i] == '\n')
                {
                    trailingNewlines++;
                    if (i > 0 && result[i - 1] == '\r') i--;
                }
                else if (result[i] == '\r')
                {
                    trailingNewlines++;
                }
                else
                {
                    break;
                }
            }

            while (trailingNewlines < 2)
            {
                result.Append(document.NewLine);
                trailingNewlines++;
            }
        }

        return result.ToString();
    }

    private static string LineEnding(string line, string fallback) =>
        line.EndsWith("\r\n", StringComparison.Ordinal) ? "\r\n"
        : line.EndsWith('\n') ? "\n"
        : line.EndsWith('\r') ? "\r"
        : fallback;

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

    private static bool ContainsH1(string text) =>
        HeadingLines(text).Any(line => line.Heading.Success && line.Heading.Groups[1].Length == 1);

    private static IEnumerable<(string Line, Match Heading)> HeadingLines(string text)
    {
        char fenceCharacter = '\0';
        int fenceLength = 0;
        bool frontMatter = false;
        bool firstLine = true;
        foreach (var line in Lines(text))
        {
            string content = line.TrimEnd('\r', '\n');
            if (firstLine)
            {
                frontMatter = content == "---";
                firstLine = false;
                if (frontMatter)
                {
                    yield return (line, Match.Empty);
                    continue;
                }
            }
            if (frontMatter)
            {
                if (content is "---" or "...") frontMatter = false;
                yield return (line, Match.Empty);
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
                yield return (line, Match.Empty);
                continue;
            }
            var heading = fenceCharacter == '\0' ? HeadingRegex().Match(content) : Match.Empty;
            yield return (line, heading);
        }
    }

    [GeneratedRegex(@"^ {0,3}(`{3,}|~{3,})(.*)$")]
    private static partial Regex FenceRegex();

    [GeneratedRegex(@"^ {0,3}(#{1,3})(?!#)[ \t]*(.*)$")]
    private static partial Regex HeadingRegex();
}
