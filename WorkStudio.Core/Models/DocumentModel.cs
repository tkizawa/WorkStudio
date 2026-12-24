using CommunityToolkit.Mvvm.ComponentModel;

namespace WorkStudio.Core.Models;

public sealed class DocumentModel
{
    public string Preamble { get; set; } = "";
    public string Title { get; set; } = "";
    public string TitleHeader { get; set; } = "";
    public string Introduction { get; set; } = "";
    public List<H2Section> Sections { get; } = [];
    public string NewLine { get; set; } = Environment.NewLine;
    public bool HasUtf8Bom { get; set; }
}

public sealed class H2Section : ObservableObject
{
    private string title = "";
    public string Title { get => title; set => SetProperty(ref title, value); }
    internal string Separator { get; set; } = "";
    public string Header { get; set; } = "";
    public string Introduction { get; set; } = "";
    public List<H3Section> Sections { get; } = [];
}

public sealed class H3Section : ObservableObject
{
    private string title = "";
    public string Title { get => title; set => SetProperty(ref title, value); }
    public string Header { get; set; } = "";
    public string Body { get; set; } = "";
}
