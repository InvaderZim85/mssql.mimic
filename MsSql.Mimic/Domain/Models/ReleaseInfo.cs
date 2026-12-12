namespace MsSql.Mimic.Domain.Models;

/// <summary>
/// Provides the information of a GitHub release, which contains a setup of the application.
/// </summary>
public sealed record ReleaseInfo
{
    /// <summary>
    /// Gets the version of the release (taken from the tag, e.g. <c>v26.12.12.600</c>).
    /// </summary>
    public required Version Version { get; init; }

    /// <summary>
    /// Gets the tag name of the release.
    /// </summary>
    public required string TagName { get; init; }

    /// <summary>
    /// Gets the name (title) of the release.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Gets the release notes (markdown text of the release).
    /// </summary>
    public string Notes { get; init; } = string.Empty;

    /// <summary>
    /// Gets the URL of the release page.
    /// </summary>
    public string HtmlUrl { get; init; } = string.Empty;

    /// <summary>
    /// Gets the publish date of the release.
    /// </summary>
    public DateTimeOffset? PublishedAt { get; init; }

    /// <summary>
    /// Gets the file name of the setup asset.
    /// </summary>
    public required string AssetName { get; init; }

    /// <summary>
    /// Gets the download URL of the setup asset.
    /// </summary>
    public required string AssetUrl { get; init; }

    /// <summary>
    /// Gets the size of the setup asset in bytes.
    /// </summary>
    public long AssetSize { get; init; }

    /// <summary>
    /// Gets the SHA-256 hash of the setup asset (hex, lower case), provided by GitHub. <see langword="null"/> if not available.
    /// </summary>
    public string? Sha256 { get; init; }
}

/// <summary>
/// Provides the progress of a download.
/// </summary>
/// <param name="BytesReceived">The number of received bytes.</param>
/// <param name="TotalBytes">The total number of bytes (0 if unknown).</param>
/// <param name="BytesPerSecond">The current download speed.</param>
public readonly record struct DownloadProgress(long BytesReceived, long TotalBytes, double BytesPerSecond)
{
    /// <summary>
    /// Gets the progress in percent (0 - 100), or <see langword="null"/> if the total size is unknown.
    /// </summary>
    public double? Percent => TotalBytes > 0 ? Math.Min(100d, BytesReceived * 100d / TotalBytes) : null;
}
