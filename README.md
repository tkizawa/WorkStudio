# WorkStudio

Markdown の H1 をタブ、H2 をセクションとして編集する Windows デスクトップアプリです。

## 必要な環境とビルド

- Windows 10 バージョン 1809 以降
- .NET 10 SDK と Windows App SDK のビルド環境
- WinUI 3 / Windows App SDK 1.8、CommunityToolkit.Mvvm 8.4

実行環境のアーキテクチャを指定してビルドします。

```powershell
dotnet build WorkStudio\WorkStudio.csproj -c Release -p:Platform=ARM64 -p:RuntimeIdentifier=win-arm64
```

x64 環境では `ARM64`、`win-arm64` をそれぞれ `x64`、`win-x64` に変更してください。
回帰テストは `dotnet run --project WorkStudio.Tests\WorkStudio.Tests.csproj` で実行します。

## 操作

- 「開く」で UTF-8 の Markdown を読み込みます。Ctrl+S で保存します。
- タブの「＋」で H1 を追加し、左下のボタンで H2 の追加・削除、H1 の名前変更・削除を行います。
- 「前置き」「H1 直下の本文」から、見出しの前にあるテキストも編集できます。
- エディタは Ctrl+Z / Ctrl+Y の取り消し・やり直し、タブ文字の入力に対応します。
- 未保存の変更があるとタイトルに `*` が付き、新規作成・ファイルを開く・終了の際に保存を確認します。

コードフェンス内の見出しは分割しません。先頭の YAML フロントマター、UTF-8 BOM、編集していない本文や改行は保持します。編集した本文の改行には、読み込み時に検出した改行形式を使います。ウィンドウ位置・サイズは `%LOCALAPPDATA%\WorkStudio\settings.json` に保存します。表示言語は Windows の表示言語に従い、日本語以外は英語を使用します。

## 構成

- `WorkStudio.Core`: Markdown モデル、パーサー、ファイル操作
- `WorkStudio`: WinUI 3 画面、MVVM ビューモデル、ウィンドウ設定
- `WorkStudio.Tests`: パース・保存・編集状態の回帰テスト
