using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Win32;

using MsSql.Mimic.Application.Services;
using MsSql.Mimic.Domain.Dtos.Export;
using MsSql.Mimic.Ui.Dialogs;
using MsSql.Mimic.Ui.Enums;

using Serilog;

using System.Globalization;
using System.IO;

namespace MsSql.Mimic.Ui.ViewModel;

/// <summary>
/// The view model of the settings import window (select file → ready → completed).
/// </summary>
/// <param name="settingsService">The service which reads and imports the settings.</param>
public sealed partial class SettingsImportWindowViewModel(SettingsImportExportService settingsService) : BaseViewModel
{
    /// <summary>
    /// The content of the selected export file.
    /// </summary>
    private SettingsExportDto? _importData;

    /// <summary>
    /// Occurs when the window should be closed.
    /// </summary>
    public event EventHandler? CloseRequested;

    /// <summary>
    /// Gets a value indicating whether settings were imported (the main window has to reload its data).
    /// </summary>
    public bool SettingsImported { get; private set; }

    /// <summary>
    /// Gets the current step.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    public partial SettingsTransferStep Step { get; private set; } = SettingsTransferStep.SelectFile;

    /// <summary>
    /// Gets the summary of the locally stored settings.
    /// </summary>
    [ObservableProperty]
    public partial SettingsSummaryDto LocalSummary { get; private set; } = new();

    /// <summary>
    /// Gets the summary of the selected export file.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSqlLogins))]
    public partial SettingsSummaryDto FileSummary { get; private set; } = new();

    /// <summary>
    /// Gets a value indicating whether the file contains connections with SQL authentication (the password has to be entered again).
    /// </summary>
    public bool HasSqlLogins => FileSummary.ConnectionsWithSqlLogin > 0;

    /// <summary>
    /// Gets the full path of the selected file.
    /// </summary>
    [ObservableProperty]
    public partial string FilePath { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the date of the export (local time).
    /// </summary>
    [ObservableProperty]
    public partial string ExportedAt { get; private set; } = "-";

    /// <summary>
    /// Gets the schema version of the export file.
    /// </summary>
    [ObservableProperty]
    public partial string SchemaVersion { get; private set; } = "-";

    /// <summary>
    /// Gets or sets the import mode.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMergeMode), nameof(IsReplaceMode))]
    public partial SettingsImportMode ImportMode { get; set; } = SettingsImportMode.Merge;

    /// <summary>
    /// Gets or sets a value indicating whether the merge mode is selected (radio button binding).
    /// </summary>
    public bool IsMergeMode
    {
        get => ImportMode == SettingsImportMode.Merge;
        set
        {
            if (value)
                ImportMode = SettingsImportMode.Merge;
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the replace mode is selected (radio button binding).
    /// </summary>
    public bool IsReplaceMode
    {
        get => ImportMode == SettingsImportMode.Replace;
        set
        {
            if (value)
                ImportMode = SettingsImportMode.Replace;
        }
    }

    /// <summary>
    /// Gets the result of the import.
    /// </summary>
    [ObservableProperty]
    public partial SettingsImportResultDto Result { get; private set; } = new();

    /// <summary>
    /// Initializes the view model (loads the number of locally stored settings).
    /// </summary>
    /// <returns>The awaitable task.</returns>
    public async Task InitAsync()
    {
        try
        {
            LocalSummary = await settingsService.LoadSummaryAsync();
        }
        catch (Exception ex)
        {
            await ShowErrorAsync(ex, ErrorMessageType.Load);
        }
    }

    /// <summary>
    /// Lets the user select an export file and reads its content (preview, nothing is imported yet).
    /// </summary>
    /// <returns>The awaitable task.</returns>
    [RelayCommand]
    private async Task BrowseAsync()
    {
        var dialog = new OpenFileDialog
        {
            Filter = SettingsExportWindowViewModel.FileFilter,
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog() != true)
            return;

        await LoadFileAsync(dialog.FileName);
    }

    /// <summary>
    /// Reads the specified export file and shows its content.
    /// </summary>
    /// <param name="filePath">The path of the export file.</param>
    /// <returns>The awaitable task.</returns>
    public async Task LoadFileAsync(string filePath)
    {
        try
        {
            var data = await settingsService.ReadAsync(filePath);

            _importData = data;
            FilePath = filePath;
            FileSummary = SettingsSummaryDto.FromExport(data);
            ExportedAt = data.ExportedAtUtc.ToLocalTime().ToString("dd.MM.yyyy · HH:mm", CultureInfo.InvariantCulture);
            SchemaVersion = $"v{data.SchemaVersion}";
            Step = SettingsTransferStep.Ready;
        }
        catch (InvalidOperationException ex)
        {
            Log.Warning(ex, "The settings file couldn't be read. Path: {path}", filePath);
            await ShowMessageAsync("Invalid file", ex.Message);
        }
        catch (Exception ex)
        {
            await ShowErrorAsync(ex, ErrorMessageType.Load);
        }
    }

    /// <summary>
    /// Imports the settings of the selected file with the selected mode.
    /// </summary>
    /// <returns>The awaitable task.</returns>
    [RelayCommand(CanExecute = nameof(CanImport))]
    private async Task ImportAsync()
    {
        if (_importData is null)
            return;

        if (ImportMode == SettingsImportMode.Replace)
        {
            var answer = await ShowQuestionAsync("Replace settings",
                $"All stored settings ({LocalSummary.Connections} connections, {LocalSummary.TableAliases} table aliases and " +
                $"{LocalSummary.ColumnAliases} column aliases) will be deleted and replaced by the content of the file. " +
                "This can't be undone.",
                "Replace", "Cancel");

            if (answer != MessageDialogResult.Affirmative)
                return;
        }

        var controller = await ShowProgressAsync("Import", "Please wait while importing the settings...");

        try
        {
            Result = await settingsService.ImportAsync(_importData, ImportMode);
            LocalSummary = await settingsService.LoadSummaryAsync();

            await controller.CloseAsync();

            SettingsImported = true;
            Step = SettingsTransferStep.Completed;

            Log.Information("Settings imported. Path: {path}, mode: {mode}", FilePath, ImportMode);
        }
        catch (Exception ex)
        {
            await controller.CloseAsync();
            await ShowErrorAsync(ex, ErrorMessageType.Save);
        }
    }

    /// <summary>
    /// Gets a value indicating whether a valid file was selected.
    /// </summary>
    /// <returns><see langword="true"/> when the import can be started; otherwise <see langword="false"/>.</returns>
    private bool CanImport() => Step == SettingsTransferStep.Ready && _importData is not null;

    /// <summary>
    /// Closes the window.
    /// </summary>
    [RelayCommand]
    private void Close()
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Gets the first file path of a drag and drop operation, if it's a single file.
    /// </summary>
    /// <param name="files">The dropped files.</param>
    /// <returns>The path of the file or <see langword="null"/>.</returns>
    public static string? GetDroppedFile(string[]? files)
    {
        return files is { Length: 1 } && File.Exists(files[0])
            ? files[0]
            : null;
    }
}
