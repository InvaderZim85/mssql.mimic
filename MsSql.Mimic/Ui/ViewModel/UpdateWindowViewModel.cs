using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using MsSql.Mimic.Application.Services;
using MsSql.Mimic.Common;
using MsSql.Mimic.Domain.Models;
using MsSql.Mimic.Ui.Enums;

using Serilog;

using System.Globalization;
using System.IO;
using System.Net.Http;

namespace MsSql.Mimic.Ui.ViewModel;

/// <summary>
/// The view model of the update window (available → downloading → downloaded / failed).
/// </summary>
/// <param name="updateService">The update service.</param>
public sealed partial class UpdateWindowViewModel(UpdateService updateService) : BaseViewModel
{
    /// <summary>
    /// The cancellation token source of the running download.
    /// </summary>
    private CancellationTokenSource? _downloadCts;

    /// <summary>
    /// Occurs when the window should be closed.
    /// </summary>
    public event EventHandler? CloseRequested;

    /// <summary>
    /// Gets a value indicating whether the user wants to install the update now.
    /// </summary>
    public bool InstallRequested { get; private set; }

    /// <summary>
    /// Gets the path of the downloaded setup.
    /// </summary>
    public string? SetupPath { get; private set; }

    /// <summary>
    /// Gets the release.
    /// </summary>
    [ObservableProperty]
    public partial ReleaseInfo? Release { get; private set; }

    /// <summary>
    /// Gets the current step.
    /// </summary>
    [ObservableProperty]
    public partial UpdateStep Step { get; private set; }

    /// <summary>
    /// Gets the installed version.
    /// </summary>
    [ObservableProperty]
    public partial string CurrentVersion { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the new version.
    /// </summary>
    [ObservableProperty]
    public partial string NewVersion { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the publishing date of the release.
    /// </summary>
    [ObservableProperty]
    public partial string PublishedAt { get; private set; } = "-";

    /// <summary>
    /// Gets the size of the setup.
    /// </summary>
    [ObservableProperty]
    public partial string SetupSize { get; private set; } = "-";

    /// <summary>
    /// Gets the release notes.
    /// </summary>
    [ObservableProperty]
    public partial string ReleaseNotes { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the download progress in percent.
    /// </summary>
    [ObservableProperty]
    public partial double Progress { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the total size of the download is unknown.
    /// </summary>
    [ObservableProperty]
    public partial bool IsProgressIndeterminate { get; private set; }

    /// <summary>
    /// Gets the progress as text (e.g. <c>42 %</c>).
    /// </summary>
    [ObservableProperty]
    public partial string ProgressPercent { get; private set; } = "0 %";

    /// <summary>
    /// Gets the received / total bytes as text.
    /// </summary>
    [ObservableProperty]
    public partial string ProgressBytes { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the download speed as text.
    /// </summary>
    [ObservableProperty]
    public partial string ProgressSpeed { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the error message of a failed download.
    /// </summary>
    [ObservableProperty]
    public partial string ErrorMessage { get; private set; } = string.Empty;

    /// <summary>
    /// Initializes the view model with the release.
    /// </summary>
    /// <param name="release">The release.</param>
    /// <returns>The awaitable task.</returns>
    public async Task InitAsync(ReleaseInfo release)
    {
        Release = release;

        CurrentVersion = $"v{UpdateService.CurrentVersion}";
        NewVersion = $"v{release.Version}";
        PublishedAt = release.PublishedAt?.ToLocalTime().ToString("dd.MM.yyyy · HH:mm", CultureInfo.InvariantCulture) ?? "-";
        SetupSize = release.AssetSize > 0 ? FormatBytes(release.AssetSize) : "-";
        ReleaseNotes = string.IsNullOrWhiteSpace(release.Notes)
            ? "No release notes available."
            : release.Notes.Replace("\r\n", "\n").Trim();

        // Already downloaded (the user chose "later" last time)? Then skip the download.
        if (await updateService.IsDownloadedAsync(release))
        {
            SetupPath = UpdateService.GetSetupPath(release);
            Step = UpdateStep.Downloaded;
            return;
        }

        Step = UpdateStep.Available;
    }

    /// <summary>
    /// Cancels a running download (e.g. when the window is closed).
    /// </summary>
    public void CancelPendingDownload()
    {
        _downloadCts?.Cancel();
    }

    /// <summary>
    /// Downloads the setup.
    /// </summary>
    /// <returns>The awaitable task.</returns>
    [RelayCommand]
    private async Task DownloadAsync()
    {
        if (Release is null || Step == UpdateStep.Downloading)
            return;

        Step = UpdateStep.Downloading;
        Progress = 0;
        ProgressPercent = "0 %";
        ProgressBytes = string.Empty;
        ProgressSpeed = string.Empty;
        IsProgressIndeterminate = Release.AssetSize <= 0;

        _downloadCts = new CancellationTokenSource();
        var progress = new Progress<DownloadProgress>(OnProgress);

        try
        {
            SetupPath = await updateService.DownloadAsync(Release, progress, _downloadCts.Token);
            Step = UpdateStep.Downloaded;
        }
        catch (OperationCanceledException) when (_downloadCts.IsCancellationRequested)
        {
            Log.Information("Update download canceled by the user.");
            Step = UpdateStep.Available;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "The update couldn't be downloaded.");

            ErrorMessage = ex switch
            {
                InvalidDataException => ex.Message,
                HttpRequestException or TaskCanceledException => "The download server couldn't be reached. Please check your internet connection.",
                IOException => "The setup couldn't be saved. Please check the free disk space.",
                _ => "An unexpected error has occurred. Details can be found in the log."
            };

            Step = UpdateStep.Failed;
        }
        finally
        {
            _downloadCts.Dispose();
            _downloadCts = null;
        }
    }

    /// <summary>
    /// Cancels the running download.
    /// </summary>
    [RelayCommand]
    private void CancelDownload()
    {
        _downloadCts?.Cancel();
    }

    /// <summary>
    /// Requests the installation (the window is closed, the setup is started by the update service).
    /// </summary>
    [RelayCommand]
    private void Install()
    {
        if (SetupPath is null)
            return;

        InstallRequested = true;
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Skips this version (no notification on startup until a newer version is released).
    /// </summary>
    /// <returns>The awaitable task.</returns>
    [RelayCommand]
    private async Task SkipAsync()
    {
        if (Release is not null)
        {
            try
            {
                await updateService.SkipVersionAsync(Release.Version);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "The skipped version couldn't be saved.");
            }
        }

        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Closes the window (remind me on the next start).
    /// </summary>
    [RelayCommand]
    private void Later()
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Opens the release page on GitHub.
    /// </summary>
    [RelayCommand]
    private void OpenReleasePage()
    {
        if (!string.IsNullOrEmpty(Release?.HtmlUrl))
            Helpers.OpenUrl(Release.HtmlUrl);
    }

    /// <summary>
    /// Updates the progress values.
    /// </summary>
    /// <param name="value">The progress.</param>
    private void OnProgress(DownloadProgress value)
    {
        var percent = value.Percent;

        IsProgressIndeterminate = percent is null;
        Progress = percent ?? 0;
        ProgressPercent = percent is null ? "-- %" : $"{percent.Value:0} %";
        ProgressBytes = value.TotalBytes > 0
            ? $"{FormatBytes(value.BytesReceived)} / {FormatBytes(value.TotalBytes)}"
            : FormatBytes(value.BytesReceived);
        ProgressSpeed = $"{FormatBytes((long)value.BytesPerSecond)}/s";
    }

    /// <summary>
    /// Formats a number of bytes (e.g. <c>12.4 MB</c>).
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The formatted value.</returns>
    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        var value = (double)bytes;
        var unit = 0;

        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return string.Format(CultureInfo.InvariantCulture, unit == 0 ? "{0:0} {1}" : "{0:0.0} {1}", value, units[unit]);
    }
}
