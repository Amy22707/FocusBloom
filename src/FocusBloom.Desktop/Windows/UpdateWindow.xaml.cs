using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using FocusBloom.Desktop.Presentation;
using FocusBloom.Infrastructure.Backup;
using FocusBloom.Infrastructure.Updates;

namespace FocusBloom.Desktop.Windows;

public partial class UpdateWindow : Window
{
    private readonly MainWindow _main;
    private readonly ReleaseUpdates _updates;
    private readonly ReleaseUpdate _update;
    private readonly CancellationToken _lifetime;
    private CancellationTokenSource? _download;
    private bool _backingUp;
    internal bool SkipVersion { get; private set; }
    internal string? Installer { get; private set; }

    internal UpdateWindow(MainWindow main, ReleaseUpdates updates, ReleaseUpdate update, CancellationToken lifetime)
    {
        InitializeComponent();
        WindowAppearance.Attach(this);
        Owner = _main = main;
        _updates = updates;
        _update = update;
        _lifetime = lifetime;
        Heading.Text = UiText.Format("发现新版本 {0}", update.Version);
        VersionInfo.Text = UiText.Format("当前版本 {0}", ReleaseUpdates.CurrentVersion)
            + (update.Size > 0 ? $"   ·   {update.Size / 1048576d:0.#} MB" : "");
        Notes.Text = update.Notes;
        if (Notes.Text.Length == 0) NotesCard.Visibility = Visibility.Collapsed;
        Hint.Text = UiText.Get(updates.Package == UpdatePackage.WindowsPortable
            ? "下载后将自动备份并打开便携版 ZIP。请退出旧版，再完整解压。"
            : "下载完成后会自动备份、退出并打开安装向导。");
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        Closing += (_, e) =>
        {
            if (_backingUp && !_lifetime.IsCancellationRequested) e.Cancel = true;
            else _download?.Cancel();
        };
    }

    private void Skip_Click(object sender, RoutedEventArgs e) { SkipVersion = true; Close(); }
    private void Later_Click(object sender, RoutedEventArgs e) => Close();
    private void Notes_Click(object sender, RoutedEventArgs e) => OpenLink(_update.ReleasePage);
    private void Mirror_Click(object sender, RoutedEventArgs e) => OpenLink(ReleaseUpdates.MirrorPage);

    private void OpenLink(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose(); }
        catch (Exception error) { Hint.Text = error.Message; }
    }

    private async void Update_Click(object sender, RoutedEventArgs e)
    {
        if (_download is not null) return;
        if (!_main.ReadyForUpdate) { Hint.Text = UiText.Get("请先结束专注或等待备份完成。"); return; }
        using var download = CancellationTokenSource.CreateLinkedTokenSource(_lifetime);
        _download = download;
        download.CancelAfter(TimeSpan.FromMinutes(10));
        SkipButton.IsEnabled = UpdateButton.IsEnabled = false;
        LaterButton.Content = UiText.Get("取消下载");
        ProgressArea.Visibility = Visibility.Visible;
        DownloadProgress.Value = 0;
        ProgressLabel.Text = UiText.Get("正在下载安装包…");
        try
        {
            var progress = new Progress<int>(percent =>
            {
                if (_backingUp || _download != download) return;
                DownloadProgress.Value = percent;
                ProgressLabel.Text = UiText.Format("正在下载 · {0}%", percent);
            });
            var backups = _main.Backups!;
            var folder = Path.Combine(backups.Service.ProfileDirectory, "updates");
            var file = await _updates.DownloadAsync(_update, folder, progress, download.Token);
            download.Token.ThrowIfCancellationRequested();
            if (!_main.ReadyForUpdate) throw new InvalidOperationException(UiText.Get("请先结束专注或等待备份完成。"));
            _backingUp = true;
            LaterButton.IsEnabled = false;
            DownloadProgress.Value = 100;
            ProgressLabel.Text = UiText.Get("正在备份本机资料…");
            await backups.BackupAsync(Path.Combine(backups.DirectoryPath, LocalBackupService.NewFileName("FocusBloom-before-update")));
            _backingUp = false;
            if (_lifetime.IsCancellationRequested) return;
            if (!_main.ReadyForUpdate) throw new InvalidOperationException(UiText.Get("请先结束专注或等待备份完成。"));
            if (_updates.Package == UpdatePackage.WindowsPortable)
                Process.Start(new ProcessStartInfo(file) { UseShellExecute = true })?.Dispose();
            else Installer = file;
            Close();
        }
        catch (OperationCanceledException) when (!IsVisible || _lifetime.IsCancellationRequested) { }
        catch (Exception error)
        {
            ProgressLabel.Text = UiText.Format(_backingUp ? "备份失败：{0}" : "更新失败：{0}", UiText.Get(error.Message));
        }
        finally
        {
            _download = null;
            _backingUp = false;
            SkipButton.IsEnabled = UpdateButton.IsEnabled = LaterButton.IsEnabled = true;
            LaterButton.Content = UiText.Get("稍后提醒");
        }
    }
}
