using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Text;
using Windows.Graphics;
using Windows.Storage.Pickers;
using Windows.System;
using WorkStudio.Core.Models;
using WorkStudio.Core.Services;
using WorkStudio.Services;
using WorkStudio.ViewModels;

namespace WorkStudio;

public sealed partial class MainWindow : Window
{
    private enum CloseChoice { Cancel, Overwrite, SaveAs, Discard }

    private static readonly Version? appVersion = typeof(MainWindow).Assembly.GetName().Version;
    private readonly FileService files = new(new MarkdownParserService());
    private readonly MarkdownParserService parser = new();
    private readonly WindowSettingsService settings = new();
    private RectInt32 normalBounds;
    private bool closing;
    private bool confirmingClose;
    private bool fileOperationInProgress;
    private string? startupError;
    private string? startupFilePath;
    public MainViewModel ViewModel { get; } = new();

    public MainWindow()
    {
        InitializeComponent();
        SetLabels();
        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        UpdateWindowTitle();
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "WorkStudio.ico"));
        RestoreBounds();
        AppWindow.Changed += AppWindow_Changed;
        AppWindow.Closing += AppWindow_Closing;
        Root.Loaded += Root_Loaded;
    }

    private void SetLabels()
    {
        H1TitleEditor.Header = Strings.Get("H1");
        NewButton.Label = Strings.Get("New");
        OpenButton.Label = Strings.Get("Open");
        RefreshButton.Label = Strings.Get("Refresh");
        SaveButton.Label = Strings.Get("Save");
        SaveAsButton.Label = Strings.Get("SaveAs");
        OpenInVSCodeButton.Label = Strings.Get("OpenInVSCode");
        PreambleButton.Content = Strings.Get("Preamble");
        IntroductionButton.Content = Strings.Get("Introduction");
        SectionsLabel.Text = Strings.Get("H3Sections");
        Editor.PlaceholderText = Strings.Get("EditorHint");
        AddSubcategoryLabel.Text = Strings.Get("AddH3");
        AutomationProperties.SetName(AddSubcategoryButton, AddSubcategoryLabel.Text);
        WrapButton.Content = Strings.Get("WrapText");
        ToolTipService.SetToolTip(OpenInVSCodeButton, Strings.Get("OpenInVSCode"));
        AutomationProperties.SetName(OpenInVSCodeButton, Strings.Get("OpenInVSCode"));
        ToolTipService.SetToolTip(RenameFileButton, Strings.Get("RenameH1"));
        AutomationProperties.SetName(RenameFileButton, Strings.Get("RenameH1"));
    }

    private void RestoreBounds()
    {
        try
        {
            if (settings.Load() is { } savedSettings)
            {
                var (saved, lastOpenedPath, wrapText) = savedSettings;
                startupFilePath = lastOpenedPath;
                WrapButton.IsChecked = wrapText;
                ApplyWrapText(wrapText);
                var area = DisplayArea.GetFromPoint(new PointInt32(saved.X, saved.Y), DisplayAreaFallback.Nearest).WorkArea;
                if (saved.X + saved.Width < area.X + 100 || saved.Y + saved.Height < area.Y + 100 ||
                    saved.X > area.X + area.Width - 100 || saved.Y > area.Y + area.Height - 100)
                    saved = new RectInt32(area.X, area.Y, Math.Min(saved.Width, area.Width), Math.Min(saved.Height, area.Height));
                AppWindow.MoveAndResize(saved);
            }
            else AppWindow.Resize(new SizeInt32(1100, 750));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException)
        {
            startupError = ex.Message;
        }
        normalBounds = new RectInt32(AppWindow.Position.X, AppWindow.Position.Y, AppWindow.Size.Width, AppWindow.Size.Height);
    }

    private void SaveWindowSettings(bool clearLastOpenedFile = false)
    {
        try
        {
            settings.Save(normalBounds, clearLastOpenedFile ? null : ViewModel.FilePath, WrapButton.IsChecked == true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _ = ShowErrorAsync(Strings.Get("SettingsError"), ex.Message);
        }
    }

    private async void Root_Loaded(object sender, RoutedEventArgs e)
    {
        if (startupError is not null) await ShowErrorAsync(Strings.Get("SettingsError"), startupError);
        else if (startupFilePath is { } path)
        {
            try
            {
                if (!File.Exists(path)) throw new FileNotFoundException(path);
                ViewModel.Load(await files.OpenAsync(path), path);
                SaveWindowSettings();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException or COMException)
            {
                await ShowErrorAsync(Strings.Get("FileError"), ex.Message);
                SaveWindowSettings(clearLastOpenedFile: true);
            }
        }
        startupFilePath = null;
    }

    private void AppWindow_Changed(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (sender.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Restored })
            normalBounds = new RectInt32(sender.Position.X, sender.Position.Y, sender.Size.Width, sender.Size.Height);
    }

    private async void AppWindow_Closing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (closing) return;
        args.Cancel = true;
        if (confirmingClose || fileOperationInProgress) return;
        confirmingClose = true;
        fileOperationInProgress = true;
        try
        {
            if (!await ConfirmCloseAsync()) return;
            try { settings.Save(normalBounds, ViewModel.FilePath, WrapButton.IsChecked == true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                await ShowErrorAsync(Strings.Get("SettingsError"), ex.Message);
                return;
            }
            closing = true;
            Close();
        }
        finally { confirmingClose = false; fileOperationInProgress = false; }
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.WindowTitle)) UpdateWindowTitle();
    }

    private void UpdateWindowTitle() => Title = $"{ViewModel.WindowTitle} {appVersion}";

    private async void New_Click(object sender, RoutedEventArgs e) => await RunFileOperationAsync(async () =>
    {
        if (await ConfirmDiscardAsync())
        {
            ViewModel.Load(new DocumentModel(), null);
            SaveWindowSettings(clearLastOpenedFile: true);
        }
    });

    private async void Open_Click(object sender, RoutedEventArgs e) => await RunFileOperationAsync(async () =>
    {
        if (!await ConfirmDiscardAsync()) return;
        var picker = new FileOpenPicker();
        picker.FileTypeFilter.Add(".md");
        picker.FileTypeFilter.Add(".markdown");
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
        try
        {
            var file = await picker.PickSingleFileAsync();
            if (file is not null)
            {
                ViewModel.Load(await files.OpenAsync(file.Path), file.Path);
                SaveWindowSettings();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException or COMException)
        {
            await ShowErrorAsync(Strings.Get("FileError"), ex.Message);
        }
    });

    private void Refresh_Click(object sender, RoutedEventArgs e) => ViewModel.RefreshCategories();

    private void SubcategoryTitle_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBlock title) return;
        for (var parent = VisualTreeHelper.GetParent(title); parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is not ListViewItem item) continue;
            title.SetBinding(TextBlock.FontWeightProperty, new Binding
            {
                Source = item,
                Path = new PropertyPath(nameof(ListViewItem.IsSelected)),
                Converter = SubcategoryTitleWeightConverter.Instance
            });
            break;
        }
    }

    private sealed class SubcategoryTitleWeightConverter : IValueConverter
    {
        public static SubcategoryTitleWeightConverter Instance { get; } = new();

        public object Convert(object value, Type targetType, object parameter, string language) =>
            value is true ? FontWeights.Bold : FontWeights.Normal;

        public object ConvertBack(object value, Type targetType, object parameter, string language) =>
            throw new NotSupportedException();
    }

    private async void Save_Click(object sender, RoutedEventArgs e) => await RunFileOperationAsync(async () => { await SaveAsync(false); });
    private async void SaveAs_Click(object sender, RoutedEventArgs e) => await RunFileOperationAsync(async () => { await SaveAsync(true); });
    private async void OpenInVSCode_Click(object sender, RoutedEventArgs e) =>
        await RunFileOperationAsync(async () =>
        {
            if (!await SaveAsync(false)) return;
            if (ViewModel.FilePath is not { } path)
            {
                await ShowErrorAsync(Strings.Get("VSCodeError"), Strings.Get("FileError"));
                return;
            }

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "code",
                    UseShellExecute = true
                };
                startInfo.ArgumentList.Add(path);
                Process.Start(startInfo);
            }
            catch (Exception ex) when (ex is Win32Exception or IOException or InvalidOperationException)
            {
                await ShowErrorAsync(Strings.Get("VSCodeError"), ex.Message);
            }
        });
    private async void SaveAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        await RunFileOperationAsync(async () => { await SaveAsync(false); });
    }

    private async Task RunFileOperationAsync(Func<Task> operation)
    {
        if (fileOperationInProgress) return;
        fileOperationInProgress = true;
        try { await operation(); }
        finally { fileOperationInProgress = false; }
    }

    private async Task<bool> SaveAsync(bool saveAs)
    {
        try
        {
            string? path = ViewModel.FilePath;
            if (saveAs || path is null)
            {
                var picker = new FileSavePicker { SuggestedFileName = path is null ? "notes" : Path.GetFileNameWithoutExtension(path) };
                picker.FileTypeChoices.Add(Strings.Get("MarkdownFiles"), [".md"]);
                WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
                var file = await picker.PickSaveFileAsync();
                if (file is null) return false;
                path = file.Path;
            }
            string snapshot = parser.Serialize(ViewModel.Document);
            await files.SaveAsync(path, ViewModel.Document);
            ViewModel.Saved(path, snapshot);
            SaveWindowSettings();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or EncoderFallbackException or COMException)
        {
            await ShowErrorAsync(Strings.Get("FileError"), ex.Message);
            return false;
        }
    }

    private async Task<bool> ConfirmDiscardAsync()
    {
        if (!ViewModel.IsDirty) return true;
        var dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot,
            Title = Strings.Get("UnsavedTitle"),
            Content = Strings.Get("UnsavedMessage"),
            PrimaryButtonText = Strings.Get("Save"),
            SecondaryButtonText = Strings.Get("Discard"),
            CloseButtonText = Strings.Get("Cancel"),
            DefaultButton = ContentDialogButton.Primary
        };
        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Secondary) return true;
        if (result != ContentDialogResult.Primary) return false;
        return await SaveAsync(false) && !ViewModel.IsDirty;
    }

    private async Task<bool> ConfirmCloseAsync()
    {
        if (!ViewModel.IsDirty) return true;

        var choice = CloseChoice.Cancel;
        var overwrite = new Button
        {
            Content = Strings.Get("OverwriteSave"),
            IsEnabled = ViewModel.FilePath is not null,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        var saveAs = new Button { Content = Strings.Get("SaveAs"), HorizontalAlignment = HorizontalAlignment.Stretch };
        var discard = new Button { Content = Strings.Get("Discard"), HorizontalAlignment = HorizontalAlignment.Stretch };
        var content = new StackPanel { Spacing = 8 };
        content.Children.Add(new TextBlock { Text = Strings.Get("UnsavedMessage"), TextWrapping = TextWrapping.Wrap });
        content.Children.Add(overwrite);
        content.Children.Add(saveAs);
        content.Children.Add(discard);

        var dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot,
            Title = Strings.Get("UnsavedTitle"),
            Content = content,
            CloseButtonText = Strings.Get("Cancel"),
            DefaultButton = ContentDialogButton.Close
        };
        overwrite.Click += (_, _) => { choice = CloseChoice.Overwrite; dialog.Hide(); };
        saveAs.Click += (_, _) => { choice = CloseChoice.SaveAs; dialog.Hide(); };
        discard.Click += (_, _) => { choice = CloseChoice.Discard; dialog.Hide(); };

        await dialog.ShowAsync();
        return choice switch
        {
            CloseChoice.Overwrite => await SaveAsync(false) && !ViewModel.IsDirty,
            CloseChoice.SaveAs => await SaveAsync(true) && !ViewModel.IsDirty,
            CloseChoice.Discard => true,
            _ => false
        };
    }

    private async Task<string?> AskHeadingAsync(string title, string initial = "")
    {
        var input = new TextBox { Header = Strings.Get("Heading"), Text = initial, MaxLength = 200 };
        var dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot, Title = title, Content = input,
            PrimaryButtonText = Strings.Get("Confirm"), CloseButtonText = Strings.Get("Cancel"),
            DefaultButton = ContentDialogButton.Primary
        };
        dialog.PrimaryButtonClick += (_, args) =>
        {
            if (string.IsNullOrWhiteSpace(input.Text) || input.Text.Contains('\r') || input.Text.Contains('\n'))
            {
                input.Header = Strings.Get("InvalidHeading");
                args.Cancel = true;
            }
        };
        return await dialog.ShowAsync() == ContentDialogResult.Primary ? input.Text.Trim() : null;
    }

    private async Task ShowErrorAsync(string message, string details)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot, Title = Strings.Get("Error"), Content = $"{message}\n\n{details}",
            CloseButtonText = Strings.Get("Confirm")
        };
        await dialog.ShowAsync();
    }

    private async void AddH2_TabClick(TabView sender, object args)
    {
        await AddH2Async();
    }
    private async void AddH3_Click(object sender, RoutedEventArgs e)
    {
        await AddH3Async();
    }
    private async Task AddH2Async()
    {
        var title = await AskHeadingAsync(Strings.Get("AddH2"));
        if (title is not null) ViewModel.AddH2(title);
    }
    private async Task AddH3Async()
    {
        var title = await AskHeadingAsync(Strings.Get("AddH3"));
        if (title is not null) ViewModel.AddH3(title);
    }
    private void CategoryActions_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: H2Section section } button &&
            Tabs.ContainerFromItem(section) is TabViewItem tab)
            tab.ContextFlyout.ShowAt(button);
    }
    private async void RenameH2_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuFlyoutItem { Tag: H2Section section }) return;
        var title = await AskHeadingAsync(Strings.Get("RenameH2"), section.Title);
        if (title is not null) ViewModel.RenameH2(section, title);
    }
    private async void RenameH3_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuFlyoutItem { Tag: H3Section section }) return;
        var title = await AskHeadingAsync(Strings.Get("RenameH3"), section.Title);
        if (title is not null) ViewModel.RenameH3(section, title);
    }
    private async void RenameH1_Click(object sender, RoutedEventArgs e)
    {
        var title = await AskHeadingAsync(Strings.Get("RenameH1"), ViewModel.Title);
        if (title is not null) ViewModel.RenameH1(title);
    }
    private void Preamble_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ShowPreamble();
        PreambleButton.IsChecked = true;
    }

    private void Introduction_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ShowIntroduction();
        IntroductionButton.IsChecked = true;
    }

    private void Wrap_Click(object sender, RoutedEventArgs e)
    {
        ApplyWrapText(WrapButton.IsChecked == true);
        SaveWindowSettings();
    }

    private void ApplyWrapText(bool wrapText)
    {
        Editor.TextWrapping = wrapText ? TextWrapping.Wrap : TextWrapping.NoWrap;
        ScrollViewer.SetHorizontalScrollBarVisibility(Editor,
            wrapText ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto);
    }
    private void Editor_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Tab) return;
        int start = Editor.SelectionStart;
        Editor.SelectedText = "\t";
        Editor.Select(start + 1, 0);
        e.Handled = true;
    }
}
