using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Threading;
using FocusBloom.Infrastructure.Backup;
using FocusBloom.Infrastructure.Updates;

namespace FocusBloom.Mac;

internal sealed partial class MainWindow
{
    private ReleaseUpdates _updates = null!;
    private readonly DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly CancellationTokenSource _updateLifetime = new();
    private bool _showingUpdate;
    private bool CanShowUpdate => !_quitting && !Busy && !_backupBusy && !_fullscreen && _activeGuide is null &&
        IsVisible && IsActive && WindowState != WindowState.Minimized && !_showingUpdate;

    private void InitializeUpdates()
    {
        var package = RuntimeInformation.OSArchitecture == Architecture.Arm64 ? UpdatePackage.MacArm64 : UpdatePackage.MacIntel;
        _updates = new ReleaseUpdates(_store, package);
        _updateTimer.Tick += async (_, _) =>
        {
            if (!_updates.Automatic || _updates.Checking || !CanShowUpdate) return;
            if (_updates.Pending is null && !_updates.IsDue(Today)) return;
            await CheckForUpdate(false);
        };
        Closed += (_, _) => { _updateTimer.Stop(); _updateLifetime.Cancel(); };
    }

    internal void StartUpdateChecks() => _updateTimer.Start();

    private Control UpdateSettings()
    {
        var automatic = new CheckBox { Content = T("每天自动检查更新", "Check for updates daily"), IsChecked = _updates.Automatic };
        automatic.IsCheckedChanged += (_, _) =>
        {
            try { _updates.Automatic = automatic.IsChecked == true; }
            catch (Exception error) { Report(error.Message); }
        };
        return new StackPanel
        {
            Spacing = 6,
            Children =
            {
                Label(T($"当前版本 {ReleaseUpdates.CurrentVersion}", $"Current version {ReleaseUpdates.CurrentVersion}")),
                automatic,
                Label(T("通过 GitHub 检查新版本，确认后才会下载。", "Checks GitHub for a new version. Downloads start only when you confirm."), 12),
                Row(AsyncButton(T("检查更新", "Check for updates"), () => CheckForUpdate(true)),
                    Button(T("百度网盘备用下载", "Baidu Netdisk mirror"), () => OpenUpdateLink(ReleaseUpdates.MirrorPage)))
            }
        };
    }

    private static void OpenUpdateLink(string target) =>
        Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();

    private async Task CheckForUpdate(bool manual)
    {
        if (_updates.Checking || _showingUpdate) return;
        if (manual) Report(T("正在检查更新…", "Checking for updates…"));
        try
        {
            var update = !manual && _updates.Pending is { } pending ? pending :
                await _updates.CheckAsync(manual, _updateLifetime.Token);
            if (_quitting || _updateLifetime.IsCancellationRequested) return;
            if (update is null)
            {
                if (manual) Report(T("已是最新版本。", "You’re up to date."));
                return;
            }
            if (_updates.Pending is null) return;
            if (!CanShowUpdate)
            {
                if (manual) Report(T($"发现新版本 {update.Version}，请在专注或备份结束后更新。", $"Version {update.Version} is available. Update after focusing or backing up."));
                return;
            }
            _showingUpdate = true;
            if (manual) Report("");
            await ShowUpdate(update);
        }
        catch (Exception error)
        {
            if (manual) Report(T("检查更新失败，您也可以使用百度网盘备用下载。", "Update check failed. You can also use the Baidu Netdisk mirror.") + " " + BuiltInName(error.Message));
        }
        finally { _showingUpdate = false; }
    }

    private async Task ShowUpdate(ReleaseUpdate update)
    {
        var window = new Window
        {
            Title = T("软件更新", "Software update"), Width = 490, MaxHeight = 590,
            SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        var panel = new StackPanel { Margin = new Thickness(24), Spacing = 14 };
        panel.Children.Add(Label(T($"发现新版本 {update.Version}", $"Version {update.Version} is available"), 21, true));
        var size = update.Size > 0 ? $"   ·   {update.Size / 1048576d:0.#} MB" : "";
        panel.Children.Add(Label(T($"当前版本 {ReleaseUpdates.CurrentVersion}", $"Current version {ReleaseUpdates.CurrentVersion}") + size, 13));
        if (update.Notes.Length > 0)
            panel.Children.Add(Card(new ScrollViewer { MaxHeight = 195, Content = Label(update.Notes) }));
        panel.Children.Add(Label(T("下载后会自动备份并打开磁盘映像。请把 FocusBloom 拖到「应用程序」并选择替换。",
            "After a backup, the disk image will open. Drag FocusBloom to Applications and choose Replace."), 13));
        var progress = new ProgressBar { Maximum = 100, IsVisible = false, Height = 6 };
        var status = Label("", 13);
        panel.Children.Add(progress);
        panel.Children.Add(status);
        panel.Children.Add(Row(Button(T("完整更新说明", "Release notes"), () => OpenUpdateLink(update.ReleasePage)),
            Button(T("百度网盘备用下载", "Baidu Netdisk mirror"), () => OpenUpdateLink(ReleaseUpdates.MirrorPage))));
        var skip = Button(T("跳过此版本", "Skip this version"), () => window.Close(true));
        var later = Button(T("稍后提醒", "Remind me later"), () => window.Close(false));
        later.IsCancel = true;
        var now = new Button { Content = T("立即更新", "Update now"), Classes = { "accent" } };
        panel.Children.Add(Row(skip, later, now));
        window.Content = new ScrollViewer { Content = panel };
        CancellationTokenSource? download = null;
        var backingUp = false;
        var installing = false;
        window.Closing += (_, args) =>
        {
            if (backingUp) args.Cancel = true;
            else download?.Cancel();
        };
        now.Click += async (_, _) =>
        {
            if (download is not null || Busy || _backupBusy) return;
            using var cancel = CancellationTokenSource.CreateLinkedTokenSource(_updateLifetime.Token);
            download = cancel;
            cancel.CancelAfter(TimeSpan.FromMinutes(10));
            skip.IsEnabled = now.IsEnabled = false;
            later.Content = T("取消下载", "Cancel download");
            progress.IsVisible = true;
            progress.Value = 0;
            status.Text = T("正在下载…", "Downloading…");
            try
            {
                var report = new Progress<int>(percent =>
                {
                    if (backingUp || download != cancel) return;
                    progress.Value = percent;
                    status.Text = T($"正在下载 · {percent}%", $"Downloading · {percent}%");
                });
                var file = await _updates.DownloadAsync(update, Path.Combine(_data, "updates"), report, cancel.Token);
                cancel.Token.ThrowIfCancellationRequested();
                if (Busy || _backupBusy) throw new InvalidOperationException(T("请先结束专注或等待备份完成。", "Finish your session or wait for the backup to complete."));
                backingUp = _backupBusy = true;
                later.IsEnabled = false;
                progress.Value = 100;
                status.Text = T("正在备份本机资料…", "Backing up your data…");
                var options = BackupPreferences;
                var backup = await Backups.CreateAsync(Path.Combine(BackupFolder(options), LocalBackupService.NewFileName("FocusBloom-before-update")));
                SaveBackupPreferences(options with { LastFile = backup.File, LastBackup = backup.Manifest.CreatedAt });
                backingUp = _backupBusy = false;
                if (_quitting || Busy) return;
                OpenUpdateLink(file);
                installing = true;
                window.Close(false);
            }
            catch (OperationCanceledException) when (!window.IsVisible) { }
            catch (Exception error)
            {
                status.Text = T("更新失败，请重试。", "Update failed. Please try again.") + " " + BuiltInName(error.Message);
            }
            finally
            {
                if (backingUp) backingUp = _backupBusy = false;
                download = null;
                skip.IsEnabled = later.IsEnabled = now.IsEnabled = true;
                later.Content = T("稍后提醒", "Remind me later");
            }
        };
        var skipped = await window.ShowDialog<bool>(this);
        _updates.Dismiss(update, skipped);
        if (installing && Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && PrepareToQuit())
            desktop.Shutdown();
    }
}
