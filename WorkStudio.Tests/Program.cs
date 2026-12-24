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

foreach (var (input, expected) in new[]
{
    ("# A\n## B\n### C\nbody", "# A\n\n---\n\n## B\n\n### C\n\nbody\n\n"),
    ("# A\n\n\nbody\n#### D\nbody", "# A\n\nbody\n#### D\nbody\n\n"),
    ("# A\r\nbody\r## B\rtext", "# A\r\n\r\nbody\r\r---\r\r## B\r\rtext\r\n\r\n"),
    ("text\n## B\nbody\n### C\nend", "text\n\n---\n\n## B\n\nbody\n\n### C\n\nend\n\n"),
    ("text\r## B\nbody", "text\r\r---\n\n## B\n\nbody\n\n"),
    ("text\n## B\rbody", "text\n\n---\r\r## B\r\rbody\n\n"),
    ("text\n \n\n## B\nbody", "text\n \n\n---\n\n## B\n\nbody\n\n"),
    ("## B\nbody", "\n---\n\n## B\n\nbody\n\n"),
    ("text\n#### D\nbody", "text\n#### D\nbody\n\n"),
    ("```\n## code\n### code\n```\n## heading\n", "```\n## code\n### code\n```\n\n---\n\n## heading\n\n"),
    ("# A", $"# A{Environment.NewLine}{Environment.NewLine}"),
    ("# A\n", "# A\n\n"),
    ("---\n# yaml\n---\n# title\n```\n## code\n```\n", "---\n# yaml\n---\n# title\n\n```\n## code\n```\n\n"),
    ("---\ntitle: note\n---\n## Category\nbody", "---\ntitle: note\n---\n\n---\n\n## Category\n\nbody\n\n"),
    ("text\n\n---\n\n## Category\nbody", "text\n\n---\n\n## Category\n\nbody\n\n"),
    ("~~~\n# code\n~~~\n# A\n \n\nbody", "~~~\n# code\n~~~\n# A\n \nbody\n\n")
})
{
    string formatted = parser.FormatForSave(parser.Parse(input));
    Check(formatted == expected, $"heading spacing: {input}");
    Check(parser.FormatForSave(parser.Parse(formatted)) == formatted, "heading spacing is idempotent");
}

foreach (var (input, expected) in new[]
{
    ("plain", $"plain{Environment.NewLine}{Environment.NewLine}"),
    ("plain\n", "plain\n\n"),
    ("plain\n\n", "plain\n\n"),
    ("", "")
})
{
    Check(parser.FormatForSave(parser.Parse(input)) == expected,
          $"saved documents end with a blank line: {input}");
}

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

var combinedVm = new MainViewModel();
combinedVm.Load(parser.Parse("# Title\n## Tab\nH2 intro\n### Item\nH3 body\n## Tab2\nText"), null);
Check(combinedVm.EditorText == "H2 intro\n### Item\nH3 body\n",
      "category editor includes its subcategory headings and bodies");
int editorTextChanges = 0;
combinedVm.PropertyChanged += (_, e) =>
{
    if (e.PropertyName == nameof(MainViewModel.EditorText)) editorTextChanges++;
};
combinedVm.RenameH3(combinedVm.SelectedH2!.Sections[0], "Renamed item");
Check(editorTextChanges > 0 && combinedVm.EditorText.Contains("### Renamed item\n"),
      "renaming a subcategory refreshes the combined category editor");
combinedVm.EditorText = "Changed intro\n### Renamed item\nChanged body\n### Added item\nAdded body\n";
var combinedSection = combinedVm.SelectedH2!;
Check(combinedSection.Introduction == "Changed intro\n" &&
      combinedSection.Sections.Count == 2 &&
      combinedSection.Sections[0].Title == "Renamed item" &&
      combinedSection.Sections[0].Body == "Changed body\n" &&
      combinedVm.H3Sections.Count == 2,
      "editing combined category content updates subcategories");
combinedVm.EditorText = "Changed intro\n### Added item\nAdded body\n";
Check(combinedSection.Sections.Count == 1 &&
      combinedVm.H3Sections.Single().Title == "Added item",
      "removing a subcategory from combined content updates the sidebar");

var renameVm = new MainViewModel();
renameVm.Load(h3Document, null);
int labelChanges = 0;
renameVm.PropertyChanged += (_, e) =>
{
    if (e.PropertyName == nameof(MainViewModel.EditorLabel)) labelChanges++;
};
var category = h3Document.Sections[0];
var subcategory = category.Sections[0];
renameVm.RenameH2(category, "Tab");
Check(!renameVm.IsDirty, "renaming a category to the same name preserves the document");
renameVm.RenameH2(category, "Category");
Check(renameVm.IsDirty && renameVm.EditorLabel == "Category" && labelChanges > 0,
      "category rename updates the editor label");
renameVm.SelectedH3 = subcategory;
labelChanges = 0;
renameVm.RenameH3(subcategory, "Subcategory");
Check(renameVm.EditorLabel == "Category › Subcategory" && labelChanges > 0 &&
      parser.Serialize(h3Document) == "# Title\n## Category\nH2 intro\n### Subcategory\nH3 body\n## Tab2\nText",
      "subcategory rename updates the label and preserves document content");
Check(renameVm.EditorText == "### Subcategory\nH3 body\n",
      "selected subcategory editor includes its heading");
renameVm.EditorText = "### Changed subcategory\nUpdated body\n#### Detail\n";
Check(subcategory.Title == "Changed subcategory" &&
      subcategory.Header == "### Changed subcategory\n" &&
      subcategory.Body == "Updated body\n#### Detail\n" &&
      renameVm.EditorLabel == "Category › Changed subcategory",
      "editing a selected subcategory updates its heading and body");
var otherCategory = h3Document.Sections[1];
renameVm.RenameH2(otherCategory, "Other category");
Check(otherCategory.Title == "Other category" && renameVm.SelectedH2 == category &&
      renameVm.EditorLabel == "Category › Changed subcategory", "rename targets the clicked category without switching editors");
renameVm.SelectedH3 = null;
Check(renameVm.EditorLabel == "Category", "deselecting a subcategory returns to the category body");
renameVm.SelectedH3 = subcategory;
renameVm.SelectedH2 = null;
Check(!renameVm.HasH3, "deselecting the category clears the subcategory selection");
renameVm.SelectedH2 = h3Document.Sections[0];
renameVm.SelectedH3 = h3Document.Sections[0].Sections[0];
renameVm.Load(parser.Parse("# Other\n"), null);
Check(!renameVm.HasH3 && renameVm.ShowSubcategoryHint && renameVm.IsEditingIntroduction,
      "loading a document without categories clears the sidebar and highlights the title body");
var selectCategoryHint = renameVm.SubcategoryHint;
renameVm.AddH2("Category");
Check(renameVm.ShowSubcategoryHint && renameVm.SubcategoryHint != selectCategoryHint &&
      !renameVm.IsEditingIntroduction, "empty sidebar distinguishes no selection from an empty category");
renameVm.AddH3("Subcategory");
Check(!renameVm.ShowSubcategoryHint, "adding a subcategory hides the empty sidebar hint");
renameVm.ShowPreamble();
Check(renameVm.IsEditingPreamble && renameVm.SubcategoryHint == selectCategoryHint,
      "selecting the preamble highlights its button and clears the category selection");

var vm = new MainViewModel();
vm.Load(document, null);
vm.EditorText = vm.EditorText.Replace("\r\n", "\n");
Check(!vm.IsDirty && parser.Serialize(document) == sample, "normalized editor value does not rewrite");
vm.SelectedH2 = document.Sections[1];
vm.EditorText = "changed\n### heading";
Check(vm.IsDirty && document.Sections[1].Introduction == "changed\r\n" &&
      document.Sections[1].Sections.Single().Title == "heading",
      "editing combined category content and preferred newlines");
vm.ShowIntroduction();
vm.EditorText = "new introduction";
Check(document.Introduction == "new introduction", "introduction editing");
vm.ShowPreamble();
vm.EditorText = "new preamble";
Check(document.Preamble == "new preamble", "preamble editing");
vm.AddH2("Child");
Check(parser.Serialize(document).Contains("## Child\r\n"), "adding sections");
vm.AddH3("Child subcategory");
Check(document.Sections[^1].Sections.Count == 1 &&
      document.Sections[^1].Sections[0].Title == "Child subcategory",
      "adding subcategories");
vm.DeleteH2();
Check(document.Sections.Count == 2, "deleting sections");

vm.H1Title = "Edited title";
Check(document.Title == "Edited title" &&
      document.TitleHeader == "# Edited title\r\n",
      "editing H1 title directly");

var noH1 = parser.Parse("前置き\n## Tab\nbody");
vm.Load(noH1, null);
vm.H1Title = "Added title";
Check(noH1.Title == "Added title" &&
      noH1.TitleHeader == $"# Added title{noH1.NewLine}",
      "adding H1 directly");

var titleVm = new MainViewModel();
var displayedTitles = new List<string>();
titleVm.PropertyChanged += (_, e) =>
{
    if (e.PropertyName == nameof(MainViewModel.H1Title)) displayedTitles.Add(titleVm.H1Title);
};
titleVm.Load(parser.Parse("# First\n"), "first.md");
titleVm.Load(parser.Parse("# Second\n"), "second.md");
titleVm.Load(parser.Parse("No heading\n"), null);
Check(displayedTitles.SequenceEqual(new[] { "First", "Second", "" }) && !titleVm.IsDirty,
      "loading documents updates and clears the displayed H1 without edits");

var refreshVm = new MainViewModel();
var refreshDocument = parser.Parse("# Title\r\n## First\r\n## Second\r\n### Selected\r\nOriginal body\r\n");
refreshDocument.HasUtf8Bom = true;
refreshVm.Load(refreshDocument, "refresh.md");
refreshVm.SelectedH2 = refreshVm.Tabs[1];
refreshVm.SelectedH3 = refreshVm.H3Sections[0];
refreshVm.RefreshCategories();
Check(!refreshVm.IsDirty && refreshVm.EditorLabel == "Second › Selected",
      "refresh preserves a clean document and its selected subcategory");
refreshVm.EditorText = "### Selected\nUpdated body\n### Added\nNew subcategory\n## Third\nNew category\n";
string editedMarkdown = parser.Serialize(refreshVm.Document);
refreshVm.RefreshCategories();
Check(refreshVm.Tabs.Select(section => section.Title).SequenceEqual(new[] { "First", "Second", "Third" }) &&
      refreshVm.H3Sections.Select(section => section.Title).SequenceEqual(new[] { "Selected", "Added" }) &&
      refreshVm.EditorLabel == "Second › Selected" &&
      refreshVm.EditorText == "### Selected\r\nUpdated body\r\n",
      "refresh shows headings added in the editor without changing the selected subcategory");
Check(refreshVm.IsDirty && refreshVm.FilePath == "refresh.md" && refreshVm.Document.HasUtf8Bom &&
      refreshVm.Document.NewLine == "\r\n" && parser.Serialize(refreshVm.Document) == editedMarkdown,
      "refresh preserves unsaved Markdown and file settings");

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
    string expectedSaved = "---\r\ntitle: メモ\r\n---\n\n---\n\n## before H1\n\n# First\r\n\r\nintro  \n\n---\r\n\r\n## One\r\n\r\nbody\n" +
        "````csharp\n# not a heading\n```\n## still code\n````\n~~~\n# also code\n~~~\n" +
        "\n### nested\n\n---\n\n## Two\n\nlast\n# Second\r\n\r\n";
    byte[] expectedBytes = [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(expectedSaved)];
    Check((await File.ReadAllBytesAsync(path)).SequenceEqual(expectedBytes), "save formats headings and preserves UTF-8 BOM");

    const string beforeAdding = "# 作業メモ\r\n\r\n---\r\n\r\n## B社対応\r\n\r\n### B社週次定例会\r\n\r\n" +
        "本文内の区切り\r\n\r\n---\r\n\r\n打ち合わせ予定\r\n\r\n---\r\n\r\n## C社対応\r\n\r\n";
    await File.WriteAllTextAsync(path, beforeAdding);
    loaded = await files.OpenAsync(path);
    Check(parser.Serialize(loaded) == beforeAdding, "category separators round trip with their original spacing");
    var addSubcategoryVm = new MainViewModel();
    addSubcategoryVm.Load(loaded, path);
    addSubcategoryVm.AddH3("B社納品処理");
    await files.SaveAsync(path, loaded);
    string afterAdding = beforeAdding.Replace("打ち合わせ予定\r\n\r\n---",
        "打ち合わせ予定\r\n\r\n### B社納品処理\r\n\r\n---", StringComparison.Ordinal);
    Check(await File.ReadAllTextAsync(path) == afterAdding,
        "adding an H3 keeps the separator with the next H2 and preserves dividers in the body");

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
