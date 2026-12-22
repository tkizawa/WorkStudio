using System.Globalization;

namespace WorkStudio;

internal static class Strings
{
    private static readonly Dictionary<string, (string Ja, string En)> Values = new()
    {
        ["Untitled"] = ("無題", "Untitled"),
        ["New"] = ("新規作成", "New"),
        ["Open"] = ("開く", "Open"),
        ["Save"] = ("保存", "Save"),
        ["SaveAs"] = ("名前を付けて保存", "Save as"),
        ["Preamble"] = ("前置き", "Preamble"),
        ["Introduction"] = ("H1 直下の本文", "H1 introduction"),
        ["Tabs"] = ("タブ", "Tabs"),
        ["H3Sections"] = ("見出し3", "Heading 3"),
        ["RenameH2"] = ("タブの名前を変更", "Rename tab"),
        ["AddH1"] = ("H1 を追加", "Add H1"),
        ["RenameH1"] = ("H1 の名前を変更", "Rename H1"),
        ["DeleteH1"] = ("H1 を削除", "Delete H1"),
        ["AddH2"] = ("H2 を追加", "Add H2"),
        ["DeleteH2"] = ("H2 を削除", "Delete H2"),
        ["Heading"] = ("見出し", "Heading"),
        ["Confirm"] = ("確定", "OK"),
        ["Cancel"] = ("キャンセル", "Cancel"),
        ["Delete"] = ("削除", "Delete"),
        ["DeleteH1Message"] = ("この H1 と配下のすべてのセクションを削除しますか？", "Delete this H1 and all of its sections?"),
        ["DeleteH2Message"] = ("このセクションを削除しますか？", "Delete this section?"),
        ["UnsavedTitle"] = ("未保存の変更", "Unsaved changes"),
        ["UnsavedMessage"] = ("変更を保存しますか？", "Save your changes?"),
        ["Discard"] = ("保存しない", "Don't save"),
        ["Error"] = ("エラー", "Error"),
        ["FileError"] = ("ファイル操作に失敗しました。", "The file operation failed."),
        ["SettingsError"] = ("ウィンドウ設定を処理できませんでした。", "Could not process window settings."),
        ["InvalidHeading"] = ("見出しには改行を含まない文字を入力してください。", "Enter a heading without line breaks."),
        ["MarkdownFiles"] = ("Markdown ファイル", "Markdown files"),
        ["EditorHint"] = ("Markdown を編集", "Edit Markdown")
    };

    public static string Get(string key) =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? Values[key].Ja : Values[key].En;
}
