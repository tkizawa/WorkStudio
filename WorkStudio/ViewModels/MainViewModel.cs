using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using WorkStudio.Core.Models;
using WorkStudio.Core.Services;

namespace WorkStudio.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly MarkdownParserService parser = new();
    private DocumentModel document = new();
    private string savedText = "";
    private string? filePath;
    private H2Section? selectedH2;
    private H3Section? selectedH3;
    private EditorPart editorPart = EditorPart.Preamble;

    private enum EditorPart { Preamble, Introduction, Section, H3Section }

    public ObservableCollection<H2Section> Tabs { get; } = [];
    public ObservableCollection<H3Section> H3Sections { get; } = [];
    public DocumentModel Document => document;
    public string Title => document.Title;
    public string H1Title
    {
        get => document.Title;
        set
        {
            string title = value.Trim();
            if (title.Length == 0 || title.Contains('\r') || title.Contains('\n') || title == document.Title) return;
            if (document.TitleHeader.Length == 0) AddH1(title);
            else RenameH1(title);
        }
    }
    public string? FilePath => filePath;
    public bool IsDirty => parser.Serialize(document) != savedText;
    public bool HasH1 => !string.IsNullOrEmpty(document.Title);
    public bool HasH2 => SelectedH2 is not null;
    public bool HasH3 => SelectedH3 is not null;
    public bool IsEditingPreamble => editorPart == EditorPart.Preamble;
    public bool IsEditingIntroduction => editorPart == EditorPart.Introduction;
    public bool ShowSubcategoryHint => H3Sections.Count == 0;
    public string SubcategoryHint => Strings.Get(HasH2 ? "NoSubcategories" : "SelectCategory");
    public string WindowTitle => $"{(IsDirty ? "* " : "")}{(document.Title.Length > 0 ? document.Title : filePath is null ? Strings.Get("Untitled") : Path.GetFileName(filePath))} - {Strings.AppName}";
    public string EditorLabel => editorPart switch
    {
        EditorPart.Preamble => Strings.Get("Preamble"),
        EditorPart.Introduction => Strings.Get("Introduction"),
        EditorPart.Section => SelectedH2?.Title ?? "",
        _ => $"{SelectedH2?.Title} › {SelectedH3?.Title}"
    };

    public H2Section? SelectedH2
    {
        get => selectedH2;
        set
        {
            if (!SetProperty(ref selectedH2, value)) return;
            editorPart = value is not null ? EditorPart.Section
                : HasH1 ? EditorPart.Introduction : EditorPart.Preamble;
            SelectedH3 = null;
            H3Sections.Clear();
            if (value is not null)
            {
                foreach (var h3 in value.Sections) H3Sections.Add(h3);
            }
            NotifyEditor();
            OnPropertyChanged(nameof(HasH2));
            NotifySubcategoryHint();
        }
    }

    public H3Section? SelectedH3
    {
        get => selectedH3;
        set
        {
            if (!SetProperty(ref selectedH3, value)) return;
            if (value is not null) editorPart = EditorPart.H3Section;
            else if (editorPart == EditorPart.H3Section) editorPart = EditorPart.Section;
            NotifyEditor();
            OnPropertyChanged(nameof(HasH3));
        }
    }

    public string EditorText
    {
        get => editorPart switch
        {
            EditorPart.Preamble => document.Preamble,
            EditorPart.Introduction => document.Introduction,
            EditorPart.Section => SelectedH2 is { } section ? GetSectionEditorText(section) : "",
            EditorPart.H3Section => SelectedH3 is { } subcategory ? GetSubcategoryEditorText(subcategory) : "",
            _ => ""
        };
        set
        {
            // TextBox normalizes line endings; a selection change must not rewrite untouched text.
            if (Normalize(value) == Normalize(EditorText)) return;
            string text = Normalize(value).Replace("\n", document.NewLine, StringComparison.Ordinal);
            switch (editorPart)
            {
                case EditorPart.Preamble: document.Preamble = text; break;
                case EditorPart.Introduction: document.Introduction = text; break;
                case EditorPart.Section when SelectedH2 is { } section: UpdateSectionEditorText(section, text); break;
                case EditorPart.H3Section when SelectedH3 is { } subcategory:
                    UpdateSubcategoryEditorText(subcategory, text);
                    break;
                default: return;
            }
            NotifyDirty();
        }
    }

    public void ShowPreamble()
    {
        SelectedH2 = null;
        SelectedH3 = null;
        editorPart = EditorPart.Preamble;
        NotifyEditor();
    }

    public void ShowIntroduction()
    {
        SelectedH2 = null;
        SelectedH3 = null;
        editorPart = HasH1 ? EditorPart.Introduction : EditorPart.Preamble;
        NotifyEditor();
    }

    public void Load(DocumentModel value, string? path)
    {
        filePath = path;
        savedText = parser.Serialize(value);
        ApplyDocument(value, value.Sections.FirstOrDefault());
    }

    public void RefreshCategories()
    {
        var refreshed = parser.Parse(parser.Serialize(document));
        refreshed.HasUtf8Bom = document.HasUtf8Bom;
        refreshed.NewLine = document.NewLine;

        H2Section? category = null;
        H3Section? subcategory = null;
        if (SelectedH2 is { } previousCategory)
        {
            category = refreshed.Sections.FirstOrDefault(section => section.Header == previousCategory.Header);
            if (category is not null && SelectedH3 is { } previousSubcategory)
                subcategory = category.Sections.FirstOrDefault(section => section.Header == previousSubcategory.Header);
            category ??= refreshed.Sections.FirstOrDefault();
        }

        ApplyDocument(refreshed, category, subcategory, IsEditingPreamble);
    }

    private void ApplyDocument(DocumentModel value, H2Section? category, H3Section? subcategory = null,
        bool showPreamble = false)
    {
        SelectedH3 = null;
        selectedH2 = null;
        H3Sections.Clear();
        document = value;
        Tabs.Clear();
        foreach (var section in value.Sections) Tabs.Add(section);
        if (category is not null)
        {
            SelectedH2 = category;
            SelectedH3 = subcategory;
        }
        else if (showPreamble) ShowPreamble();
        else ShowIntroduction();
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(H1Title));
        OnPropertyChanged(nameof(SelectedH2));
        OnPropertyChanged(nameof(HasH1));
        OnPropertyChanged(nameof(HasH2));
        NotifyEditor();
        NotifySubcategoryHint();
        NotifyDirty();
    }

    public void Saved(string path, string savedContents)
    {
        filePath = path;
        savedText = savedContents;
        NotifyDirty();
    }

    public void RenameH1(string title)
    {
        if (document.Title == title) return;
        document.Title = title;
        document.TitleHeader = document.TitleHeader.Length == 0
            ? $"# {title}{document.NewLine}"
            : $"# {title}{document.NewLine}";
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(H1Title));
        OnPropertyChanged(nameof(HasH1));
        NotifyDirty();
    }

    public void AddH1(string title)
    {
        document.Title = title;
        document.TitleHeader = $"# {title}{document.NewLine}";
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(H1Title));
        OnPropertyChanged(nameof(HasH1));
        NotifyDirty();
    }

    public void AddH2(string title)
    {
        var section = new H2Section { Title = title, Header = $"## {title}{document.NewLine}" };
        document.Sections.Add(section);
        Tabs.Add(section);
        SelectedH2 = section;
        NotifyDirty();
    }

    public void AddH3(string title)
    {
        if (SelectedH2 is not { } section) return;
        var subcategory = new H3Section { Title = title, Header = $"### {title}{document.NewLine}" };
        section.Sections.Add(subcategory);
        H3Sections.Add(subcategory);
        SelectedH3 = subcategory;
        NotifySubcategoryHint();
        NotifyDirty();
    }

    public void DeleteH2()
    {
        if (SelectedH2 is not { } section) return;
        int index = Tabs.IndexOf(section);
        document.Sections.Remove(section);
        Tabs.Remove(section);
        SelectedH2 = Tabs.Count == 0 ? null : Tabs[Math.Min(index, Tabs.Count - 1)];
        if (SelectedH2 is null) ShowIntroduction();
        NotifyDirty();
    }

    public void RenameH2(H2Section section, string title)
    {
        if (section.Title == title) return;
        section.Title = title;
        section.Header = $"## {title}{document.NewLine}";
        OnPropertyChanged(nameof(EditorLabel));
        NotifyDirty();
    }

    public void RenameH3(H3Section section, string title)
    {
        if (section.Title == title) return;
        section.Title = title;
        section.Header = $"### {title}{document.NewLine}";
        if (editorPart == EditorPart.Section ||
            editorPart == EditorPart.H3Section && SelectedH3 == section)
            OnPropertyChanged(nameof(EditorText));
        OnPropertyChanged(nameof(EditorLabel));
        NotifyDirty();
    }

    private static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
    private string GetSectionEditorText(H2Section section)
    {
        var result = new System.Text.StringBuilder(section.Introduction);
        foreach (var subcategory in section.Sections)
        {
            if (result.Length > 0 && result[^1] is not '\n' and not '\r')
                result.Append(document.NewLine);
            result.Append(subcategory.Header);
            if (subcategory.Body.Length > 0 && result.Length > 0 && result[^1] is not '\n' and not '\r')
                result.Append(document.NewLine);
            result.Append(subcategory.Body);
        }
        return result.ToString();
    }
    private string GetSubcategoryEditorText(H3Section subcategory)
    {
        var result = new System.Text.StringBuilder(subcategory.Header);
        if (subcategory.Body.Length > 0 && result.Length > 0 && result[^1] is not '\n' and not '\r')
            result.Append(document.NewLine);
        result.Append(subcategory.Body);
        return result.ToString();
    }
    private void UpdateSectionEditorText(H2Section section, string text)
    {
        var parsed = parser.ParseH2Content(text);
        section.Introduction = parsed.Introduction;

        int commonCount = Math.Min(section.Sections.Count, parsed.Sections.Count);
        for (int i = 0; i < commonCount; i++)
        {
            section.Sections[i].Title = parsed.Sections[i].Title;
            section.Sections[i].Header = parsed.Sections[i].Header;
            section.Sections[i].Body = parsed.Sections[i].Body;
        }

        for (int i = section.Sections.Count - 1; i >= parsed.Sections.Count; i--)
        {
            section.Sections.RemoveAt(i);
            H3Sections.RemoveAt(i);
        }
        for (int i = commonCount; i < parsed.Sections.Count; i++)
        {
            section.Sections.Add(parsed.Sections[i]);
            H3Sections.Add(parsed.Sections[i]);
        }
        NotifySubcategoryHint();
    }
    private void UpdateSubcategoryEditorText(H3Section subcategory, string text)
    {
        var parsed = parser.ParseH3Content(text);
        if (parsed.Header.Length > 0)
        {
            subcategory.Title = parsed.Title;
            subcategory.Header = parsed.Header;
            subcategory.Body = parsed.Body;
            OnPropertyChanged(nameof(EditorLabel));
        }
        else
        {
            subcategory.Body = text;
        }
    }
    private void NotifyEditor()
    {
        OnPropertyChanged(nameof(EditorText));
        OnPropertyChanged(nameof(EditorLabel));
        OnPropertyChanged(nameof(IsEditingPreamble));
        OnPropertyChanged(nameof(IsEditingIntroduction));
    }
    private void NotifySubcategoryHint()
    {
        OnPropertyChanged(nameof(SubcategoryHint));
        OnPropertyChanged(nameof(ShowSubcategoryHint));
    }
    private void NotifyDirty() { OnPropertyChanged(nameof(IsDirty)); OnPropertyChanged(nameof(WindowTitle)); }
}
