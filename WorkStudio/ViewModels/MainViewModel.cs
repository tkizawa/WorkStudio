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
    private H1Section? selectedH1;
    private H2Section? selectedH2;
    private EditorPart editorPart = EditorPart.Preamble;

    private enum EditorPart { Preamble, Introduction, Section }

    public ObservableCollection<H1Section> Tabs { get; } = [];
    public ObservableCollection<H2Section> Sections { get; } = [];
    public DocumentModel Document => document;
    public string? FilePath => filePath;
    public bool IsDirty => parser.Serialize(document) != savedText;
    public bool HasH1 => SelectedH1 is not null;
    public bool HasH2 => SelectedH2 is not null;
    public string WindowTitle => $"{(IsDirty ? "* " : "")}{(filePath is null ? Strings.Get("Untitled") : Path.GetFileName(filePath))} - WorkStudio";
    public string EditorLabel => editorPart switch
    {
        EditorPart.Preamble => Strings.Get("Preamble"),
        EditorPart.Introduction => Strings.Get("Introduction"),
        _ => SelectedH2?.Title ?? ""
    };

    public H1Section? SelectedH1
    {
        get => selectedH1;
        set
        {
            if (!SetProperty(ref selectedH1, value)) return;
            Sections.Clear();
            if (value is not null)
                foreach (var section in value.Sections) Sections.Add(section);
            SelectedH2 = Sections.FirstOrDefault();
            if (SelectedH2 is null) ShowIntroduction();
            OnPropertyChanged(nameof(HasH1));
        }
    }

    public H2Section? SelectedH2
    {
        get => selectedH2;
        set
        {
            if (!SetProperty(ref selectedH2, value)) return;
            if (value is not null) editorPart = EditorPart.Section;
            NotifyEditor();
            OnPropertyChanged(nameof(HasH2));
        }
    }

    public string EditorText
    {
        get => editorPart switch
        {
            EditorPart.Preamble => document.Preamble,
            EditorPart.Introduction => SelectedH1?.Introduction ?? "",
            _ => SelectedH2?.Body ?? ""
        };
        set
        {
            // TextBox normalizes line endings; a selection change must not rewrite untouched text.
            if (Normalize(value) == Normalize(EditorText)) return;
            string text = Normalize(value).Replace("\n", document.NewLine, StringComparison.Ordinal);
            switch (editorPart)
            {
                case EditorPart.Preamble: document.Preamble = text; break;
                case EditorPart.Introduction when SelectedH1 is not null: SelectedH1.Introduction = text; break;
                case EditorPart.Section when SelectedH2 is not null: SelectedH2.Body = text; break;
                default: return;
            }
            NotifyDirty();
        }
    }

    public void ShowPreamble()
    {
        SelectedH2 = null;
        editorPart = EditorPart.Preamble;
        NotifyEditor();
    }

    public void ShowIntroduction()
    {
        SelectedH2 = null;
        editorPart = SelectedH1 is null ? EditorPart.Preamble : EditorPart.Introduction;
        NotifyEditor();
    }

    public void Load(DocumentModel value, string? path)
    {
        selectedH1 = null;
        selectedH2 = null;
        document = value;
        filePath = path;
        savedText = parser.Serialize(value);
        Tabs.Clear();
        Sections.Clear();
        foreach (var section in value.Sections) Tabs.Add(section);
        SelectedH1 = Tabs.FirstOrDefault();
        if (SelectedH1 is null) ShowPreamble();
        OnPropertyChanged(nameof(SelectedH1));
        OnPropertyChanged(nameof(SelectedH2));
        OnPropertyChanged(nameof(HasH1));
        OnPropertyChanged(nameof(HasH2));
        NotifyEditor();
        NotifyDirty();
    }

    public void Saved(string path, string savedContents)
    {
        filePath = path;
        savedText = savedContents;
        NotifyDirty();
    }

    public void AddH1(string title)
    {
        var section = new H1Section { Title = title, Header = $"# {title}{document.NewLine}" };
        document.Sections.Add(section);
        Tabs.Add(section);
        SelectedH1 = section;
        NotifyDirty();
    }

    public void RenameH1(string title)
    {
        if (SelectedH1 is null || SelectedH1.Title == title) return;
        SelectedH1.Title = title;
        SelectedH1.Header = $"# {title}{document.NewLine}";
        NotifyDirty();
    }

    public void DeleteH1()
    {
        if (SelectedH1 is not { } section) return;
        int index = Tabs.IndexOf(section);
        document.Sections.Remove(section);
        Tabs.Remove(section);
        SelectedH1 = Tabs.Count == 0 ? null : Tabs[Math.Min(index, Tabs.Count - 1)];
        if (SelectedH1 is null) ShowPreamble();
        NotifyDirty();
    }

    public void AddH2(string title)
    {
        if (SelectedH1 is null) return;
        var section = new H2Section { Title = title, Header = $"## {title}{document.NewLine}" };
        SelectedH1.Sections.Add(section);
        Sections.Add(section);
        SelectedH2 = section;
        NotifyDirty();
    }

    public void DeleteH2()
    {
        if (SelectedH1 is null || SelectedH2 is not { } section) return;
        int index = Sections.IndexOf(section);
        SelectedH1.Sections.Remove(section);
        Sections.Remove(section);
        SelectedH2 = Sections.Count == 0 ? null : Sections[Math.Min(index, Sections.Count - 1)];
        if (SelectedH2 is null) ShowIntroduction();
        NotifyDirty();
    }

    private static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
    private void NotifyEditor() { OnPropertyChanged(nameof(EditorText)); OnPropertyChanged(nameof(EditorLabel)); }
    private void NotifyDirty() { OnPropertyChanged(nameof(IsDirty)); OnPropertyChanged(nameof(WindowTitle)); }
}
