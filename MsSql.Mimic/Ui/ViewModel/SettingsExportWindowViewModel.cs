using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Win32;

using MsSql.Mimic.Application.Services;
using MsSql.Mimic.Domain.Dtos.Export;
using MsSql.Mimic.Ui.Enums;

using Serilog;

using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace MsSql.Mimic.Ui.ViewModel;

/// <summary>
/// The view model of the settings export window (ready → completed).
/// </summary>
/// <param name="settingsService">The service which exports the settings.</param>
public sealed partial class SettingsExportWindowViewModel(SettingsImportExportService settingsService) : BaseViewModel
{
    /// <summary>
    /// The file filter of the export file.
    /// </summary>
    internal const string FileFilter = "MsSql.Mimic settings (*.json)|*.json|All files (*.*)|*.*";

    /// <summary>
    /// Occurs when the window should be closed.
    /// </summary>
    public event EventHandler? CloseRequested;

    /// <summary>
    /// Gets the current step.
    /// </summary>
    [ObservableProperty]
    public partial SettingsTransferStep Step { get; private set; } = SettingsTransferStep.Ready;

    /// <summary>
    /// Gets the summary of the locally stored settings.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSqlLogins))]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    public partial SettingsSummaryDto Summary { get; private set; } = new();

    /// <summary>
    /// Gets a value indicating whether at least one connection uses SQL authentication (the password is not exported).
    /// </summary>
    public bool HasSqlLogins => Summary.ConnectionsWithSqlLogin > 0;

    /// <summary>
    /// Gets the path of the created export file.
    /// </summary>
    [ObservableProperty]
    public partial string ExportedFilePath { get; private set; } = string.Empty;

    /// <summary>
    /// Initializes the view model (loads the number of stored settings).
    /// </summary>
    /// <returns>The awaitable task.</returns>
    public async Task InitAsync()
    {
        try
        {
            Summary = await settingsService.LoadSummaryAsync();
        }
        catch (Exception ex)
        {
            await ShowErrorAsync(ex, ErrorMessageType.Load);
        }
    }

    /// <summary>
    /// Asks for the target file and exports all settings.
    /// </summary>
    /// <returns>The awaitable task.</returns>
    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportAsync()
    {
        var dialog = new SaveFileDialog
        {
            Filter = FileFilter,
            DefaultExt = ".json",
            AddExtension = true,
            FileName = $"MsSql.Mimic-settings-{DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.json"
        };

        if (dialog.ShowDialog() != true)
            return;

        var controller = await ShowProgressAsync("Export", "Please wait while exporting the settings...");

        try
        {
            await settingsService.ExportAsync(dialog.FileName);
            await controller.CloseAsync();

            ExportedFilePath = dialog.FileName;
            Step = SettingsTransferStep.Completed;

            Log.Information("Settings exported. Path: {path}", dialog.FileName);
        }
        catch (Exception ex)
        {
            await controller.CloseAsync();
            await ShowErrorAsync(ex, ErrorMessageType.Save);
        }
    }

    /// <summary>
    /// Gets a value indicating whether there is something to export.
    /// </summary>
    /// <returns><see langword="true"/> when at least one setting is stored; otherwise <see langword="false"/>.</returns>
    private bool CanExport() => !Summary.IsEmpty;

    /// <summary>
    /// Opens the folder of the export file in the Windows Explorer and selects the file.
    /// </summary>
    [RelayCommand]
    private void OpenFolder()
    {
        if (string.IsNullOrEmpty(ExportedFilePath) || !File.Exists(ExportedFilePath))
            return;

        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{ExportedFilePath}\"")
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "The folder of the export file couldn't be opened.");
        }
    }

    /// <summary>
    /// Closes the window.
    /// </summary>
    [RelayCommand]
    private void Close()
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }
}
