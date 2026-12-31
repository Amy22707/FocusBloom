using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using FocusBloom.Core.Storage;

namespace FocusBloom.Infrastructure.Updates;

public enum UpdatePackage { WindowsInstaller, WindowsPortable, MacArm64, MacIntel }

public sealed record ReleaseUpdate(Version Version, Uri Installer, byte[] Digest, string Notes, long Size)
{
    public string ReleasePage => $"{ReleaseUpdates.ReleasesPage}/tag/v{Version}";
}

public sealed class ReleaseUpdates(IFocusStore store, UpdatePackage package, HttpClient? client = null)
{
    public const string ReleasesPage = "https://github.com/Amy22707/FocusBloom/releases";
    public const string MirrorPage = "https://amy22707.github.io/amy-studio/focusbloom/#baidu-download";
    private const string LatestApi = "https://api.github.com/repos/Amy22707/FocusBloom/releases/latest";
    private static readonly HttpClient SharedClient = new();
    private readonly HttpClient _client = client ?? SharedClient;
    private DateOnly? _lastCheck = DateOnly.TryParseExact(store.GetSetting("updates.lastCheck"), "O",
        CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
    private bool _automatic = store.GetSetting("updates.automatic") != "False";
    public UpdatePackage Package => package;
    public static Version CurrentVersion { get; } = Version.Parse(typeof(ReleaseUpdates).Assembly.GetName().Version!.ToString(3));
    public bool Checking { get; private set; }
    public ReleaseUpdate? Pending { get; private set; }

    public bool Automatic
    {
        get => _automatic;
        set
        {
            store.SaveSetting("updates.automatic", value.ToString());
            _automatic = value;
            if (!value) Pending = null;
        }
    }

    public bool IsDue(DateOnly date) => Automatic && !Checking && _lastCheck != date;

    public void Dismiss(ReleaseUpdate update, bool skip)
    {
        Pending = null;
        if (skip) store.SaveSetting("updates.skip", update.Version.ToString());
    }

    public async Task<ReleaseUpdate?> CheckAsync(bool manual, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (Checking || (!manual && !IsDue(today))) return null;
        Checking = true;
        try
        {
            Pending = null;
            _lastCheck = today;
            store.SaveSetting("updates.lastCheck", today.ToString("O", CultureInfo.InvariantCulture));
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            using var request = new HttpRequestMessage(HttpMethod.Get, LatestApi);
            request.Headers.UserAgent.ParseAdd("FocusBloom/" + CurrentVersion);
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var response = await _client.SendAsync(request, timeout.Token);
            response.EnsureSuccessStatusCode();
            using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(timeout.Token));
            var update = ReadRelease(json.RootElement, CurrentVersion, package, store.GetSetting("appearance.language") == "en");
            if (update is not null && (manual || Automatic && update.Version.ToString() != store.GetSetting("updates.skip")))
                Pending = update;
            return update;
        }
        finally { Checking = false; }
    }

    public static ReleaseUpdate? ReadRelease(JsonElement release, Version installedVersion, UpdatePackage package, bool english = false)
    {
        var tag = release.GetProperty("tag_name").GetString() ?? "";
        if (!tag.StartsWith('v') || !Version.TryParse(tag[1..], out var version) ||
            version.Build < 0 || version.Revision >= 0 || release.GetProperty("draft").GetBoolean() ||
            release.GetProperty("prerelease").GetBoolean() || version <= installedVersion)
            return null;

        var filename = package switch
        {
            UpdatePackage.WindowsInstaller => "FocusBloom-Windows-x64.msi",
            UpdatePackage.WindowsPortable => "FocusBloom-Windows-x64-Offline.zip",
            UpdatePackage.MacArm64 => "FocusBloom-macOS-arm64.dmg",
            UpdatePackage.MacIntel => "FocusBloom-macOS-x64.dmg",
            _ => throw new ArgumentOutOfRangeException(nameof(package))
        };
        var expected = new Uri($"{ReleasesPage}/download/{tag}/{filename}");
        var asset = release.GetProperty("assets").EnumerateArray().FirstOrDefault(item =>
            item.GetProperty("name").GetString() == filename &&
            item.GetProperty("browser_download_url").GetString() == expected.AbsoluteUri);
        if (asset.ValueKind == JsonValueKind.Undefined ||
            !asset.TryGetProperty("digest", out var digestProperty) ||
            digestProperty.GetString() is not { Length: 71 } digest ||
            !digest.StartsWith("sha256:", StringComparison.Ordinal) || !digest[7..].All(Uri.IsHexDigit))
            throw new InvalidDataException("此版本缺少可验证的更新包。");

        var body = release.TryGetProperty("body", out var description) ? description.GetString() ?? "" : "";
        var size = asset.TryGetProperty("size", out var length) ? length.GetInt64() : 0;
        return new(version, expected, Convert.FromHexString(digest[7..]), Summary(body, english), size);
    }

    private static string Summary(string body, bool english)
    {
        var lines = body.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var zh = Array.FindIndex(lines, line => line.StartsWith('#') && line.Contains("更新"));
        var en = Array.FindIndex(lines, line => line.StartsWith('#') &&
            line.Replace('’', '\'').Contains("What's new", StringComparison.OrdinalIgnoreCase));
        var heading = english && en >= 0 ? en : zh >= 0 ? zh : en;
        var section = heading < 0 ? lines : lines.Skip(heading + 1).TakeWhile(line => !line.StartsWith('#'));
        var notes = section.Where(line => line.StartsWith("- ") || line.StartsWith("* "))
            .Take(5).Select(line => "•  " + line[2..].Replace("**", "").Replace("`", ""));
        var text = string.Join("\n\n", notes);
        if (text.Length == 0) text = section.FirstOrDefault(line => !line.StartsWith('#')) ?? "";
        return text.Length > 600 ? text[..600] + "…" : text;
    }

    public async Task<string> DownloadAsync(ReleaseUpdate update, string directory, IProgress<int> progress, CancellationToken token)
    {
        Directory.CreateDirectory(directory);
        var installer = Path.Combine(directory, Path.GetFileNameWithoutExtension(update.Installer.AbsolutePath)
            + "-" + update.Version + Path.GetExtension(update.Installer.AbsolutePath));
        var temporary = Path.Combine(directory, Guid.NewGuid() + ".download");
        try
        {
            using var response = await _client.GetAsync(update.Installer, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength ?? update.Size;
            long received = 0;
            var lastPercent = -1;
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using var source = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            await using (var target = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, useAsync: true))
            {
                var buffer = new byte[65536];
                int count;
                while ((count = await source.ReadAsync(buffer, token).ConfigureAwait(false)) != 0)
                {
                    hash.AppendData(buffer, 0, count);
                    await target.WriteAsync(buffer.AsMemory(0, count), token).ConfigureAwait(false);
                    received += count;
                    if (total <= 0) continue;
                    var percent = (int)Math.Min(99, received * 100 / total);
                    if (percent == lastPercent) continue;
                    progress.Report(percent);
                    lastPercent = percent;
                }
            }
            if (!CryptographicOperations.FixedTimeEquals(hash.GetHashAndReset(), update.Digest))
                throw new InvalidDataException("安装包校验失败，请重新下载。");
            token.ThrowIfCancellationRequested();
            File.Move(temporary, installer, overwrite: true);
            progress.Report(100);
            return installer;
        }
        finally { File.Delete(temporary); }
    }
}
