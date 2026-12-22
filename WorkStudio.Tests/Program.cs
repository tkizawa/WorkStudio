using System.Text;
using WorkStudio.Core.Services;
using WorkStudio.ViewModels;

var parser = new MarkdownParserService();
var sample = "---\r\ntitle: メモ\r\n---\n## before H1\n# First\r\nintro  \n## One\r\nbody\n" +
    "````csharp\n# not a heading\n```\n## still code\n````\n~~~\n# also code\n~~~\n" +
    "### nested\n## Two\nlast\n# Second";
var document = parser.Parse(sample);
Check(parser.Serialize(document) == sample, "mixed newline round trip");
Check(document.Title == "First" && document.Sections.Count == 2, "H1 filename and H2 tabs");
Check(document.Preamble.Contains("## before H1"), "H2 before H1 remains in preamble");
Check(document.Introduction == "intro  \n", "H1 introduction");
Check(document.Sections[0].Introduction.Contains("## still code"), "long fence");
Check(document.Sections[0].Sections.Count == 1 &&
      document.Sections[0].Sections[0].Title == "nested",
      "H3 left sidebar item");
var frontMatter = parser.Parse("---\n# comment\nvalue: x\n---\n# heading\n");
Check(frontMatter.Title == "heading" && frontMatter.Preamble.Contains("# comment"), "front matter headings");
var unterminatedHeader = parser.Parse("# heading");
unterminatedHeader.Introduction = "intro";
Check(parser.Serialize(unterminatedHeader) == $"# heading{unterminatedHeader.NewLine}intro", "content after unterminated header");
var unterminatedH2 = parser.Parse("# heading\n## section");
unterminatedH2.Sections[0].Introduction = "body";
Check(parser.Serialize(unterminatedH2) == "# heading\n## section\nbody", "content after unterminated H2");

foreach (string text in new[] { "", "# A", "# A\n## B", "plain", "```\n# no\n```\n# yes\n", "# A\r## B\rbody" })
    Check(parser.Serialize(parser.Parse(text)) == text, $"round trip: {text}");

var compactHeadings = parser.Parse("#タイトル\n本文\n##タブ1\n内容\n## タブ2\n内容2");
Check(compactHeadings.Title == "タイトル", "compact H1 heading");
Check(compactHeadings.Sections.Count == 2 &&
      compactHeadings.Sections[0].Title == "タブ1" &&
      compactHeadings.Sections[1].Title == "タブ2",
      "compact H2 headings");

var h2Only = parser.Parse("前置き\n## TEST21\n内容21\n## TEST22\n内容22");
Check(h2Only.Sections.Count == 2 &&
      h2Only.Sections[0].Title == "TEST21" &&
      h2Only.Sections[1].Title == "TEST22",
      "H2 tabs without H1");
Check(h2Only.Preamble == "前置き\n", "H2-only preamble");

var h3Document = parser.Parse("# Title\n## Tab\nH2 intro\n### Item\nH3 body\n## Tab2\nText");
Check(h3Document.Sections[0].Sections.Count == 1 &&
      h3Document.Sections[0].Sections[0].Title == "Item" &&
      h3Document.Sections[0].Sections[0].Body == "H3 body\n",
      "H3 parsing under H2");
Check(parser.Serialize(h3Document) == "# Title\n## Tab\nH2 intro\n### Item\nH3 body\n## Tab2\nText",
      "H3 serialization");

var vm = new MainViewModel();
vm.Load(document, null);
vm.EditorText = vm.EditorText.Replace("\r\n", "\n");
Check(!vm.IsDirty && parser.Serialize(document) == sample, "normalized editor value does not rewrite");
vm.SelectedH2 = document.Sections[1];
vm.EditorText = "changed\n### heading";
Check(vm.IsDirty && document.Sections[1].Introduction == "changed\r\n### heading", "editing and preferred newlines");
vm.ShowIntroduction();
vm.EditorText = "new introduction";
Check(document.Introduction == "new introduction", "introduction editing");
vm.ShowPreamble();
vm.EditorText = "new preamble";
Check(document.Preamble == "new preamble", "preamble editing");
vm.AddH2("Child");
Check(parser.Serialize(document).Contains("## Child\r\n"), "adding sections");
vm.DeleteH2();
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
