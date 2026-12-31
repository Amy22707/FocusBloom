using System.IO;
using System.Text.Json;
using System.Net;
using System.Net.Http;
using FocusBloom.Infrastructure.Updates;
using FocusBloom.Infrastructure.Storage;
using Xunit;

namespace FocusBloom.Tests;

public sealed class ReleaseUpdateTests
{
    [Theory]
    [InlineData(UpdatePackage.WindowsPortable, "FocusBloom-Windows-x64-Offline.zip")]
    [InlineData(UpdatePackage.MacArm64, "FocusBloom-macOS-arm64.dmg")]
    [InlineData(UpdatePackage.MacIntel, "FocusBloom-macOS-x64.dmg")]
    public void EachPlatformGetsItsOwnDownloadAndOnlyTheReleaseHighlights(UpdatePackage package, string filename)
    {
        using var json = JsonDocument.Parse(Metadata("8.0.0", filename));
        var update = Assert.IsType<ReleaseUpdate>(ReleaseUpdates.ReadRelease(json.RootElement, new Version(1, 0, 2), package));
        Assert.EndsWith(filename, update.Installer.AbsoluteUri);
        Assert.Contains("每周作业", update.Notes);
        Assert.DoesNotContain("安装步骤", update.Notes);
        var english = ReleaseUpdates.ReadRelease(json.RootElement, new Version(1, 0, 2), package, english: true);
        Assert.Equal("•  Weekly tasks", english!.Notes);
    }

    [Fact]
    public async Task DailyChecksAndSkippedVersionsSurviveRestartWhileManualChecksStillWork()
    {
        var root = Directory.CreateTempSubdirectory("FocusBloom-Updates");
        try
        {
            var store = new SqliteFocusStore(Path.Combine(root.FullName, "test.db"));
            var handler = new ReleaseHandler();
            using var client = new HttpClient(handler);
            ReleaseUpdates Open() => new(store, UpdatePackage.WindowsInstaller, client);
            var updates = Open();
            var available = Assert.IsType<ReleaseUpdate>(await updates.CheckAsync(false, default));
            updates.Dismiss(available, false);
            Assert.Null(updates.Pending);
            Assert.Null(await Open().CheckAsync(false, default));
            Assert.Equal(1, handler.Requests);
            store.SaveSetting("updates.lastCheck", "2000-01-01");
            var tomorrow = Open();
            Assert.NotNull(await tomorrow.CheckAsync(false, default));
            tomorrow.Dismiss(available, true);
            store.SaveSetting("updates.lastCheck", "2000-01-01");
            var skipped = Open();
            Assert.NotNull(await skipped.CheckAsync(false, default));
            Assert.Null(skipped.Pending);
            Assert.NotNull(await skipped.CheckAsync(true, default));
            Assert.NotNull(skipped.Pending);
            handler.Version = "8.0.1";
            store.SaveSetting("updates.lastCheck", "2000-01-01");
            var next = Open();
            Assert.NotNull(await next.CheckAsync(false, default));
            Assert.NotNull(next.Pending);
            updates.Automatic = false;
            store.SaveSetting("updates.lastCheck", "2000-01-01");
            var disabled = Open();
            Assert.Null(await disabled.CheckAsync(false, default));
            Assert.NotNull(await disabled.CheckAsync(true, default));
            Assert.Equal(6, handler.Requests);
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); root.Delete(true); }
    }

    [Fact]
    public async Task InvalidOrCancelledDownloadsLeaveNoInstallerOrPartialFiles()
    {
        var root = Directory.CreateTempSubdirectory("FocusBloom-Download");
        try
        {
            var store = new SqliteFocusStore(Path.Combine(root.FullName, "test.db"));
            using var client = new HttpClient(new ReleaseHandler());
            var updates = new ReleaseUpdates(store, UpdatePackage.WindowsInstaller, client);
            var update = Assert.IsType<ReleaseUpdate>(await updates.CheckAsync(true, default));
            var folder = Path.Combine(root.FullName, "updates");
            await Assert.ThrowsAsync<InvalidDataException>(() => updates.DownloadAsync(update, folder, new Progress<int>(), default));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => updates.DownloadAsync(update, folder, new Progress<int>(), new CancellationToken(true)));
            Assert.Empty(Directory.GetFiles(folder));
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); root.Delete(true); }
    }

    private static string Metadata(string version, string filename) => JsonSerializer.Serialize(new
    {
        tag_name = "v" + version, draft = false, prerelease = false,
        body = "## 更新\n- 每周作业\n\n## What’s new\n- Weekly tasks\n\n## Windows 安装\n- 安装步骤",
        assets = new[] { new { name = filename, browser_download_url = $"{ReleaseUpdates.ReleasesPage}/download/v{version}/{filename}",
            digest = "sha256:" + new string('a', 64) } }
    });

    private sealed class ReleaseHandler : HttpMessageHandler
    {
        public int Requests { get; private set; }
        public string Version { get; set; } = "8.0.0";
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(request.RequestUri!.Host == "api.github.com"
                    ? Metadata(Version, "FocusBloom-Windows-x64.msi") : "incomplete download")
            });
        }
    }

    [Fact]
    public void UpdateRequiresNewStableVersionAndVerifiedInstallerFromTheProject()
    {
        const string installer = "https://github.com/Amy22707/FocusBloom/releases/download/v1.0.1/FocusBloom-Windows-x64.msi";
        var installed = new Version(1, 0, 0);
        using var stable = Release(installer);
        var update = Assert.IsType<ReleaseUpdate>(ReleaseUpdates.ReadRelease(stable.RootElement, installed, UpdatePackage.WindowsInstaller));
        Assert.Equal(new Version(1, 0, 1), update.Version);
        Assert.Equal(installer, update.Installer.AbsoluteUri);
        Assert.Equal(32, update.Digest.Length);
        Assert.Null(ReleaseUpdates.ReadRelease(stable.RootElement, update.Version, UpdatePackage.WindowsInstaller));
        using var preview = Release(installer, prerelease: true);
        Assert.Null(ReleaseUpdates.ReadRelease(preview.RootElement, installed, UpdatePackage.WindowsInstaller));
        using var differentOrigin = Release("https://example.com/FocusBloom-Windows-x64.msi");
        Assert.Throws<InvalidDataException>(() => ReleaseUpdates.ReadRelease(differentOrigin.RootElement, installed, UpdatePackage.WindowsInstaller));
        using var invalidDigest = Release(installer, digest: "sha256:missing");
        Assert.Throws<InvalidDataException>(() => ReleaseUpdates.ReadRelease(invalidDigest.RootElement, installed, UpdatePackage.WindowsInstaller));
    }

    private static JsonDocument Release(string url, bool prerelease = false, string? digest = null) =>
        JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            tag_name = "v1.0.1", draft = false, prerelease,
            assets = new[] { new { name = "FocusBloom-Windows-x64.msi", browser_download_url = url, digest = digest ?? "sha256:" + new string('a', 64) } }
        }));
}
