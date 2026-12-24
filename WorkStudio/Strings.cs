using System.Globalization;

namespace WorkStudio;

internal static class Strings
{
    public const string AppName = "WoodStream WorkStudio";

    private static readonly Dictionary<string, (string Ja, string En)> Values = new()
    {
        ["Untitled"] = ("無題", "Untitled"),
        ["New"] = ("新規作成", "New"),
        ["Open"] = ("開く", "Open"),
        ["Refresh"] = ("更新", "Refresh"),
        ["Save"] = ("保存", "Save"),
        ["OverwriteSave"] = ("上書き保存", "Save"),
        ["SaveAs"] = ("名前を付けて保存", "Save as"),
        ["OpenInVSCode"] = ("VS Codeで開く", "Open in VS Code"),
        ["Preamble"] = ("タイトル前の内容", "Content before title"),
        ["H1"] = ("タイトル", "Title"),
        ["Introduction"] = ("タイトルの本文", "Title body"),
        ["Tabs"] = ("タブ", "Tabs"),
        ["H3Sections"] = ("サブカテゴリ", "Subcategories"),
        ["SelectCategory"] = ("カテゴリを選択してください。", "Select a category."),
        ["NoSubcategories"] = ("サブカテゴリがありません。", "No subcategories."),
        ["CategoryActions"] = ("カテゴリの操作", "Category actions"),
        ["SubcategoryActions"] = ("サブカテゴリの操作", "Subcategory actions"),
        ["WrapText"] = ("折り返し", "Word wrap"),
        ["RenameH2"] = ("カテゴリの名前を変更", "Rename category"),
        ["RenameH3"] = ("サブカテゴリの名前を変更", "Rename subcategory"),
        ["AddH1"] = ("タイトルを追加", "Add title"),
        ["RenameH1"] = ("タイトルの名前を変更", "Rename title"),
        ["DeleteH1"] = ("タイトルを削除", "Delete title"),
        ["AddH2"] = ("カテゴリを追加", "Add category"),
        ["AddH3"] = ("サブカテゴリを追加", "Add subcategory"),
        ["DeleteH2"] = ("カテゴリを削除", "Delete category"),
        ["Heading"] = ("見出し", "Heading"),
        ["Confirm"] = ("確定", "OK"),
        ["Cancel"] = ("キャンセル", "Cancel"),
        ["Delete"] = ("削除", "Delete"),
        ["DeleteH1Message"] = ("このタイトルと配下のすべてのセクションを削除しますか？", "Delete this title and all of its sections?"),
        ["DeleteH2Message"] = ("このカテゴリを削除しますか？", "Delete this category?"),
        ["UnsavedTitle"] = ("未保存の変更", "Unsaved changes"),
        ["UnsavedMessage"] = ("変更を保存しますか？", "Save your changes?"),
        ["Discard"] = ("保存しない", "Don't save"),
        ["Error"] = ("エラー", "Error"),
        ["FileError"] = ("ファイル操作に失敗しました。", "The file operation failed."),
        ["VSCodeError"] = ("Visual Studio Codeを起動できません。", "Could not launch Visual Studio Code."),
        ["SettingsError"] = ("ウィンドウ設定を処理できませんでした。", "Could not process window settings."),
        ["InvalidHeading"] = ("見出しには改行を含まない文字を入力してください。", "Enter a heading without line breaks."),
        ["MarkdownFiles"] = ("Markdown ファイル", "Markdown files"),
        ["EditorHint"] = ("Markdown を編集", "Edit Markdown")
    };

    public static string Get(string key) =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? Values[key].Ja : Values[key].En;
}
