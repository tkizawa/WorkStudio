# WorkStudio

Markdown の H1 をタイトル、H2 をカテゴリ、H3 をサブカテゴリとして編集する Windows デスクトップアプリです。

## 必要な環境とビルド

- Windows 10 バージョン 1809 以降
- .NET 10 SDK と Windows App SDK のビルド環境
- WinUI 3 / Windows App SDK 1.8、CommunityToolkit.Mvvm 8.4

リポジトリのルートから起動します。実行環境のアーキテクチャが自動的に選択されます。

```powershell
dotnet run
```

Release ビルドの場合：

```powershell
dotnet build WorkStudio.csproj -c Release
```

回帰テストは `dotnet run --project WorkStudio.Tests\WorkStudio.Tests.csproj` で実行します。

## 操作

- 「開く」で UTF-8 の Markdown を読み込みます。Ctrl+S で保存します。
- 上部の「VS Codeで開く」ボタンで保存してから Visual Studio Code で開きます。
- 起動時に、前回開いていた Markdown ファイルを自動で開きます。
- タブの「＋」でカテゴリを追加できます。
- 左下の「＋」で選択中のカテゴリにサブカテゴリを追加できます。
- 左下の編集ボタンで、選択中のカテゴリとサブカテゴリの名前をそれぞれ変更できます。
- 左側の「タイトル」入力欄またはその横の編集ボタンでタイトルを変更できます。
  H1 のない文書では入力すると H1 を追加します。
- 「カテゴリの本文」から最初の H1 より前のテキストを、
  「タイトルの本文」から H1 直下のテキストを編集できます。
- エディタは Ctrl+Z / Ctrl+Y の取り消し・やり直し、タブ文字の入力に対応します。
- 未保存の変更があるとタイトルに `*` が付き、新規作成・ファイルを開く・終了の際に保存を確認します。
- 終了時は上書き保存、名前を付けて保存、保存しない、キャンセルを選択できます。
  保存先のない文書では上書き保存を選択できません。

コードフェンス内の見出しは分割しません。先頭の YAML フロントマター、
UTF-8 BOM、編集していない本文や改行は保持します。
編集した本文の改行には、読み込み時に検出した改行形式を使います。
保存時は H1・H2・H3 の直後の空行を１行に揃え、最終行の後にも空行を１行追加します。
H2・H3 の直前に空行がなければ追加します。
ウィンドウ位置・サイズと前回開いたファイルは
`%LOCALAPPDATA%\WorkStudio\settings.json` に保存します。
表示言語は Windows の表示言語に従い、日本語以外は英語を使用します。

## 構成

- `WorkStudio.Core`: Markdown モデル、パーサー、ファイル操作
- `WorkStudio`: WinUI 3 画面、MVVM ビューモデル、ウィンドウ設定
- `WorkStudio.Tests`: パース・保存・編集状態の回帰テスト
