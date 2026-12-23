namespace MsSql.Mimic.Ui.Services;

/// <summary>
/// Shows the windows to export and import the settings (connections, table and column aliases).
/// </summary>
public interface ISettingsTransferDialogService
{
    /// <summary>
    /// Shows the export window.
    /// </summary>
    /// <returns>The awaitable task.</returns>
    Task ShowExportAsync();

    /// <summary>
    /// Shows the import window.
    /// </summary>
    /// <returns>A task that represents the operation. The task result is <see langword="true"/> when settings were imported and the caller has to reload its data.</returns>
    Task<bool> ShowImportAsync();
}
