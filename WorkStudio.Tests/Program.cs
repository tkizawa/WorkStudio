using System.Text;
using WorkStudio.Core.Services;
using WorkStudio.ViewModels;

var parser = new MarkdownParserService();
var sample = "---\r\ntitle: メモ\r\n---\n## before H1\n# First\r\nintro  \n## One\r\nbody\n" +
    "````csharp\n# not a heading\n```\n## still code\n````\n~~~\n# also code\n~~~\n" +
    "### nested\n## Two\nlast\n# Second";
var document = parser.Parse(sample);
Check(parser.Serialize(document) == sample, "mixed newline round trip");
Check(document.Sections.Count == 2 && document.Sections[0].Sections.Count == 2, "fenced heading recognition");
Check(document.Preamble.Contains("## before H1"), "H2 before H1 remains in preamble");
Check(document.Sections[0].Introduction == "intro  \n", "H1 introduction");
Check(document.Sections[0].Sections[0].Body.Contains("## still code"), "long fence");
var frontMatter = parser.Parse("---\n# comment\nvalue: x\n---\n# heading\n");
Check(frontMatter.Sections.Count == 1 && frontMatter.Preamble.Contains("# comment"), "front matter headings");
var unterminatedHeader = parser.Parse("# heading");
unterminatedHeader.Sections[0].Introduction = "intro";
Check(parser.Serialize(unterminatedHeader) == $"# heading{unterminatedHeader.NewLine}intro", "content after unterminated header");
var unterminatedH2 = parser.Parse("# heading\n## section");
unterminatedH2.Sections[0].Sections[0].Body = "body";
Check(parser.Serialize(unterminatedH2) == "# heading\n## section\nbody", "content after unterminated H2");

foreach (string text in new[] { "", "# A", "# A\n## B", "plain", "```\n# no\n```\n# yes\n", "# A\r## B\rbody" })
    Check(parser.Serialize(parser.Parse(text)) == text, $"round trip: {text}");

var vm = new MainViewModel();
vm.Load(document, null);
vm.EditorText = vm.EditorText.Replace("\r\n", "\n");
Check(!vm.IsDirty && parser.Serialize(document) == sample, "normalized editor value does not rewrite");
vm.SelectedH2 = document.Sections[0].Sections[1];
vm.EditorText = "changed\n### heading";
Check(vm.IsDirty && document.Sections[0].Sections[1].Body == "changed\r\n### heading", "editing and preferred newlines");
vm.ShowIntroduction();
vm.EditorText = "new introduction";
Check(document.Sections[0].Introduction == "new introduction", "introduction editing");
vm.ShowPreamble();
vm.EditorText = "new preamble";
Check(document.Preamble == "new preamble", "preamble editing");
vm.AddH1("New");
vm.AddH2("Child");
Check(parser.Serialize(document).Contains("# New\r\n## Child\r\n"), "adding sections");
vm.DeleteH2();
vm.DeleteH1();
Check(document.Sections.Count == 2, "deleting sections");

var files = new FileService(parser);
string directory = Path.Combine(Path.GetTempPath(), $"WorkStudio-tests-{Guid.NewGuid():N}");
Directory.CreateDirectory(directory);
try
{
    string path = Path.Combine(directory, "test.md");
    byte[] bytes = [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(sample)];
    await File.WriteAllBytesAsync(path, bytes);
    var loaded = await files.OpenAsync(path);
    await files.SaveAsync(path, loaded);
    Check((await File.ReadAllBytesAsync(path)).SequenceEqual(bytes), "UTF-8 BOM and byte round trip");
    await File.WriteAllBytesAsync(path, [0xff]);
    try { await files.OpenAsync(path); throw new Exception("Invalid UTF-8 was accepted."); }
    catch (DecoderFallbackException) { }
}
finally
{
    Directory.Delete(directory, recursive: true);
}
Console.WriteLine("All tests passed.");

static void Check(bool condition, string name)
{
    if (!condition) throw new Exception($"Failed: {name}");
}
