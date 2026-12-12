using MsSql.Mimic.Domain.Models;

using Serilog;

using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace MsSql.Mimic.Application.Services;

/// <summary>
/// Checks the GitHub releases for a new version, downloads the setup and starts the installation.
/// </summary>
/// <remarks>
/// Convention for a release:
/// <list type="bullet">
/// <item>Tag = version with a leading "v", e.g. <c>v26.12.12.600</c> (pre-releases and drafts are ignored)</item>
/// <item>Asset = the Inno Setup file, e.g. <c>MsSql.Mimic-Setup.exe</c></item>
/// </list>
/// </remarks>
public sealed class UpdateService
{
    /// <summary>
    /// The API URL of the latest (non-pre-release) GitHub release.
    /// </summary>
    private const string LatestReleaseUrl = "https://api.github.com/repos/InvaderZim85/mssql.mimic/releases/latest";

    /// <summary>
    /// The command line arguments for the setup: silent installation with progress window, the application is
    /// closed (if still running) and restarted by the setup afterward (see [Run] section of the Inno Setup script).
    /// </summary>
    private const string SetupArguments = "/SILENT /SP- /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS";

    /// <summary>
    /// The shared http client.
    /// </summary>
    private readonly HttpClient _client = CreateClient();

    /// <summary>
    /// The JSON options for the settings file.
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>
    /// The path of the settings file (contains the skipped version).
    /// </summary>
    private readonly string _settingsPath = Path.Combine(AppContext.BaseDirectory, "Update.json");

    /// <summary>
    /// Gets the directory, which contains the downloaded setups.
    /// </summary>
    private static readonly string DownloadDirectory = Path.Combine(Path.GetTempPath(), "MsSql.Mimic", "Update");

    /// <summary>
    /// Gets the version of the running application.
    /// </summary>
    public static Version CurrentVersion { get; } = Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0);

    /// <summary>
    /// Checks if there is a newer version available.
    /// </summary>
    /// <param name="ignoreSkippedVersion"><see langword="true"/> to report a version, which was skipped by the user (manual check).</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The release, or <see langword="null"/> if there is no newer version.</returns>
    public async Task<ReleaseInfo?> CheckForUpdateAsync(bool ignoreSkippedVersion, CancellationToken ct = default)
    {
        CleanupOldDownloads();

        var release = await GetLatestReleaseAsync(ct);
        if (release is null)
            return null;

        if (release.Version <= CurrentVersion)
        {
            Log.Information("No update available. Current: {current}, latest: {latest}", CurrentVersion, release.Version);
            return null;
        }

        if (!ignoreSkippedVersion && await GetSkippedVersionAsync(ct) == release.Version)
        {
            Log.Information("Update {version} was skipped by the user.", release.Version);
            return null;
        }

        Log.Information("Update available: {version}", release.Version);
        return release;
    }

    /// <summary>
    /// Loads the latest release from GitHub.
    /// </summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The release, or <see langword="null"/> if there is no (usable) release.</returns>
    private async Task<ReleaseInfo?> GetLatestReleaseAsync(CancellationToken ct = default)
    {
        using var response = await _client.GetAsync(LatestReleaseUrl, ct);

        // 404 = there is no release yet
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        return ParseRelease(document.RootElement);
    }

    /// <summary>
    /// Marks the version as skipped, so the user isn't notified again on startup.
    /// </summary>
    /// <param name="version">The version.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The awaitable task.</returns>
    public async Task SkipVersionAsync(Version version, CancellationToken ct = default)
    {
        var settings = new UpdateSettings { SkippedVersion = version.ToString() };
        await File.WriteAllTextAsync(_settingsPath, JsonSerializer.Serialize(settings, JsonOptions), ct);
    }

    /// <summary>
    /// Gets the path of the setup file of the release.
    /// </summary>
    /// <param name="release">The release.</param>
    /// <returns>The path.</returns>
    public static string GetSetupPath(ReleaseInfo release)
    {
        return Path.Combine(DownloadDirectory, release.Version.ToString(), Path.GetFileName(release.AssetName));
    }

    /// <summary>
    /// Checks if the setup of the release was already downloaded completely (e.g. the user chose "later").
    /// </summary>
    /// <param name="release">The release.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns><see langword="true"/> if the setup exists and is valid.</returns>
    public async Task<bool> IsDownloadedAsync(ReleaseInfo release, CancellationToken ct = default)
    {
        var path = GetSetupPath(release);
        if (!File.Exists(path))
            return false;

        try
        {
            await VerifyFileAsync(path, release, ct);
            return true;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    /// <summary>
    /// Downloads the setup of the release.
    /// </summary>
    /// <param name="release">The release.</param>
    /// <param name="progress">Receives the download progress.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The path of the downloaded setup.</returns>
    /// <exception cref="InvalidDataException">The downloaded file is incomplete or damaged.</exception>
    public async Task<string> DownloadAsync(ReleaseInfo release, IProgress<DownloadProgress>? progress, CancellationToken ct = default)
    {
        var targetPath = GetSetupPath(release);
        var tempPath = targetPath + ".part";

        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);

        try
        {
            using var response = await _client.GetAsync(release.AssetUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();

            var total = response.Content.Headers.ContentLength ?? release.AssetSize;

            await using (var source = await response.Content.ReadAsStreamAsync(ct))
            await using (var target = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 81_920, useAsync: true))
            {
                var buffer = new byte[81_920];
                var received = 0L;
                var stopwatch = Stopwatch.StartNew();
                var lastReport = TimeSpan.Zero;
                int read;

                while ((read = await source.ReadAsync(buffer, ct)) > 0)
                {
                    await target.WriteAsync(buffer.AsMemory(0, read), ct);
                    received += read;

                    // Report max. 10 times per second
                    if (stopwatch.Elapsed - lastReport < TimeSpan.FromMilliseconds(100))
                        continue;

                    lastReport = stopwatch.Elapsed;
                    progress?.Report(new DownloadProgress(received, total, received / Math.Max(stopwatch.Elapsed.TotalSeconds, 0.001)));
                }

                progress?.Report(new DownloadProgress(received, total, received / Math.Max(stopwatch.Elapsed.TotalSeconds, 0.001)));
            }

            await VerifyFileAsync(tempPath, release, ct);

            File.Move(tempPath, targetPath, overwrite: true);
            Log.Information("Update {version} downloaded: {path}", release.Version, targetPath);

            return targetPath;
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    /// <summary>
    /// Starts the setup. The application must be closed afterward, so the files can be replaced.
    /// </summary>
    /// <param name="setupPath">The path of the setup.</param>
    public static void StartInstaller(string setupPath)
    {
        Log.Information("Start update installation: {path}", setupPath);

        Process.Start(new ProcessStartInfo(setupPath)
        {
            Arguments = SetupArguments,
            UseShellExecute = true
        });
    }

    #region Helpers

    /// <summary>
    /// Creates the http client (GitHub requires a user agent).
    /// </summary>
    /// <returns>The client.</returns>
    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };

        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("MsSql.Mimic", CurrentVersion.ToString()));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");

        return client;
    }

    /// <summary>
    /// Converts the JSON of the GitHub API into a release.
    /// </summary>
    /// <param name="root">The JSON root element.</param>
    /// <returns>The release or <see langword="null"/> if the release is not usable.</returns>
    private static ReleaseInfo? ParseRelease(JsonElement root)
    {
        if (GetBool(root, "draft") || GetBool(root, "prerelease"))
            return null;

        var tagName = GetString(root, "tag_name");
        if (!TryParseVersion(tagName, out var version))
        {
            Log.Warning("The tag '{tag}' of the latest release is not a valid version.", tagName);
            return null;
        }

        if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
            return null;

        var setups = assets.EnumerateArray()
            .Where(w => GetString(w, "name").EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            .ToList();

        // Prefer the file with "setup" in the name
        var asset = setups.FirstOrDefault(f => GetString(f, "name").Contains("setup", StringComparison.OrdinalIgnoreCase));
        if (asset.ValueKind == JsonValueKind.Undefined)
            asset = setups.FirstOrDefault();

        if (asset.ValueKind == JsonValueKind.Undefined)
        {
            Log.Warning("The release '{tag}' doesn't contain a setup (*.exe).", tagName);
            return null;
        }

        // GitHub provides the hash as "digest": "sha256:<hex>"
        var digest = GetString(asset, "digest");
        var sha256 = digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)
            ? digest["sha256:".Length..].ToLowerInvariant()
            : null;

        return new ReleaseInfo
        {
            Version = version,
            TagName = tagName,
            Name = GetString(root, "name"),
            Notes = GetString(root, "body"),
            HtmlUrl = GetString(root, "html_url"),
            PublishedAt = root.TryGetProperty("published_at", out var published) &&
                          published.ValueKind == JsonValueKind.String &&
                          published.TryGetDateTimeOffset(out var date)
                ? date
                : null,
            AssetName = GetString(asset, "name"),
            AssetUrl = GetString(asset, "browser_download_url"),
            AssetSize = asset.TryGetProperty("size", out var size) && size.TryGetInt64(out var bytes) ? bytes : 0,
            Sha256 = sha256
        };
    }

    /// <summary>
    /// Converts a tag (e.g. <c>v26.12.12.600</c>) into a version.
    /// </summary>
    /// <param name="tag">The tag.</param>
    /// <param name="version">The version.</param>
    /// <returns><see langword="true"/> if the tag is a valid version.</returns>
    private static bool TryParseVersion(string tag, out Version version)
    {
        var value = tag.Trim().TrimStart('v', 'V');

        // Ignore suffixes like "-beta"
        var index = value.IndexOfAny(['-', '+', ' ']);
        if (index > 0)
            value = value[..index];

        var success = Version.TryParse(value, out var parsed);
        version = parsed ?? new Version(0, 0);
        return success;
    }

    /// <summary>
    /// Verifies the size and the hash (if provided by GitHub) of the downloaded file.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <param name="release">The release.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The awaitable task.</returns>
    /// <exception cref="InvalidDataException">The file is incomplete or damaged.</exception>
    private static async Task VerifyFileAsync(string path, ReleaseInfo release, CancellationToken ct)
    {
        var length = new FileInfo(path).Length;
        if (release.AssetSize > 0 && length != release.AssetSize)
            throw new InvalidDataException($"The downloaded file is incomplete ({length:N0} of {release.AssetSize:N0} bytes).");

        if (string.IsNullOrEmpty(release.Sha256))
            return;

        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81_920, useAsync: true);
        var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, ct));

        if (!string.Equals(hash, release.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The checksum of the downloaded file doesn't match (SHA-256).");
    }

    /// <summary>
    /// Loads the version, which was skipped by the user.
    /// </summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The version or <see langword="null"/>.</returns>
    private async Task<Version?> GetSkippedVersionAsync(CancellationToken ct)
    {
        try
        {
            if (!File.Exists(_settingsPath))
                return null;

            var settings = JsonSerializer.Deserialize<UpdateSettings>(await File.ReadAllTextAsync(_settingsPath, ct));
            return Version.TryParse(settings?.SkippedVersion, out var version) ? version : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            Log.Warning(ex, "The update settings couldn't be loaded.");
            return null;
        }
    }

    /// <summary>
    /// Removes the downloads of versions, which are already installed.
    /// </summary>
    private static void CleanupOldDownloads()
    {
        try
        {
            if (!Directory.Exists(DownloadDirectory))
                return;

            foreach (var directory in Directory.EnumerateDirectories(DownloadDirectory))
            {
                if (Version.TryParse(Path.GetFileName(directory), out var version) && version <= CurrentVersion)
                    Directory.Delete(directory, recursive: true);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Old update downloads couldn't be removed.");
        }
    }

    /// <summary>
    /// Deletes the file and ignores any error.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Ignore
        }
    }

    /// <summary>
    /// Gets the string value of a property (empty string if missing).
    /// </summary>
    private static string GetString(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;
    }

    /// <summary>
    /// Gets the bool value of a property (false if missing).
    /// </summary>
    private static bool GetBool(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;
    }

    /// <summary>
    /// The persisted update settings.
    /// </summary>
    private sealed class UpdateSettings
    {
        /// <summary>
        /// Gets or sets the version, which was skipped by the user.
        /// </summary>
        public string? SkippedVersion { get; init; }
    }

    #endregion
}
