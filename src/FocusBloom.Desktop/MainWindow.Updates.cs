using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using FocusBloom.Desktop.Presentation;
using FocusBloom.Desktop.Windows;
using FocusBloom.Infrastructure.Updates;
using Microsoft.Win32;

namespace FocusBloom.Desktop;

public partial class MainWindow
{
    private readonly DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly CancellationTokenSource _updateLifetime = new();
    private ReleaseUpdates _updates = null!;
    private ReleaseUpdate? _availableUpdate;
    private bool _showingUpdate;
    public event Action<string>? InstallUpdateRequested;

    private void InitializeUpdates()
    {
        _updates = new ReleaseUpdates(_store, IsInstalledCopy() ? UpdatePackage.WindowsInstaller : UpdatePackage.WindowsPortable);
        AutoUpdateToggle.IsChecked = _updates.Automatic;
        UpdateStatus.Text = UiText.Format("当前版本 {0}", ReleaseUpdates.CurrentVersion);
        _updateTimer.Tick += async (_, _) => await CheckAutomaticallyAsync();
        Closed += (_, _) => StopUpdateChecks();
    }

    private static bool IsInstalledCopy()
    {
        using var saved = Registry.CurrentUser.OpenSubKey(@"Software\FocusBloom");
        var folder = saved?.GetValue("InstallDirectory") as string;
        if (folder is null && saved?.GetValue("Installed") is not null)
        {
            // Earlier installers recorded only the Start menu shortcut.
            var shortcut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "FocusBloom.lnk");
            if (File.Exists(shortcut) && Type.GetTypeFromProgID("WScript.Shell") is { } shellType)
            {
                try
                {
                    dynamic shell = Activator.CreateInstance(shellType)!;
                    folder = Path.GetDirectoryName((string)shell.CreateShortcut(shortcut).TargetPath);
                }
                catch (System.Runtime.InteropServices.COMException) { }
            }
        }
        folder ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "FocusBloom");
        return string.Equals(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory),
            Path.TrimEndingDirectorySeparator(folder), StringComparison.OrdinalIgnoreCase);
    }

    internal void StartUpdateChecks() => _updateTimer.Start();

    internal void StopUpdateChecks()
    {
        _updateTimer.Stop();
        _updateLifetime.Cancel();
    }

    private void AutoUpdate_Click(object sender, RoutedEventArgs e)
    {
        try { _updates.Automatic = AutoUpdateToggle.IsChecked == true; }
        catch (Exception error)
        {
            AutoUpdateToggle.IsChecked = _updates.Automatic;
            UpdateStatus.Text = error.Message;
        }
    }

    internal bool ReadyForUpdate => !_updateLifetime.IsCancellationRequested && _viewModel.CanConfigure &&
        !_viewModel.HasUnsavedRecord && Backups?.CanOperate == true;

    private bool CanPrompt => ReadyForUpdate && IsVisible && IsActive && IsEnabled && WindowState != WindowState.Minimized &&
        !_fullscreen && _currentGuide is null && !_showingUpdate;

    private async Task CheckAutomaticallyAsync()
    {
        if (!_updates.Automatic || _updates.Checking || !CanPrompt) return;
        if (_updates.Pending is { } pending) ShowUpdate(pending);
        else if (_updates.IsDue(DateOnly.FromDateTime(DateTime.Today))) await CheckForUpdateAsync(false);
    }

    private async void CheckUpdates_Click(object sender, RoutedEventArgs e) => await CheckForUpdateAsync(true);

    private async Task CheckForUpdateAsync(bool manual)
    {
        if (_updates.Checking || _showingUpdate) return;
        CheckUpdatesButton.IsEnabled = false;
        InstallUpdateButton.Visibility = UpdateMirrorButton.Visibility = Visibility.Collapsed;
        UpdateStatus.Text = UiText.Get("正在检查更新…");
        try
        {
            _availableUpdate = await _updates.CheckAsync(manual, _updateLifetime.Token);
            if (_updateLifetime.IsCancellationRequested) return;
            if (_availableUpdate is null)
            {
                UpdateStatus.Text = UiText.Format("当前版本 {0} 已是最新版本。", ReleaseUpdates.CurrentVersion);
                return;
            }
            UpdateStatus.Text = UiText.Format("当前版本 {0}，可更新到 {1}。", ReleaseUpdates.CurrentVersion, _availableUpdate.Version);
            InstallUpdateButton.Visibility = Visibility.Visible;
            if (_updates.Pending is not null && CanPrompt) ShowUpdate(_availableUpdate);
            else if (manual && !ReadyForUpdate) UpdateStatus.Text += " " + UiText.Get("请先结束专注或等待备份完成。");
        }
        catch (OperationCanceledException) when (_updateLifetime.IsCancellationRequested) { }
        catch (Exception error)
        {
            UpdateStatus.Text = UiText.Format("检查更新失败：{0}", UiText.Get(error.Message));
            UpdateMirrorButton.Visibility = Visibility.Visible;
        }
        finally { CheckUpdatesButton.IsEnabled = true; }
    }

    private void InstallUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (_availableUpdate is null) return;
        if (!ReadyForUpdate) { UpdateStatus.Text = UiText.Get("请先结束专注或等待备份完成。"); return; }
        ShowUpdate(_availableUpdate);
    }

    private void ShowUpdate(ReleaseUpdate update)
    {
        if (_showingUpdate) return;
        _showingUpdate = true;
        try
        {
            var dialog = new UpdateWindow(this, _updates, update, _updateLifetime.Token);
            dialog.ShowDialog();
            _updates.Dismiss(update, dialog.SkipVersion);
            if (dialog.Installer is { } installer && ReadyForUpdate) InstallUpdateRequested?.Invoke(installer);
        }
        catch (Exception error) { UpdateStatus.Text = error.Message; }
        finally { _showingUpdate = false; }
    }

    private void UpdateMirror_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo(ReleaseUpdates.MirrorPage) { UseShellExecute = true })?.Dispose(); }
        catch (Exception error) { UpdateStatus.Text = error.Message; }
    }
}
