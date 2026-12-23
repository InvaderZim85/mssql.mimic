namespace MsSql.Mimic.Ui.Enums;

/// <summary>
/// The steps of the settings export / import windows.
/// </summary>
public enum SettingsTransferStep
{
    /// <summary>
    /// Import only: no file has been selected yet.
    /// </summary>
    SelectFile,

    /// <summary>
    /// Everything is prepared, the user can start the export / import.
    /// </summary>
    Ready,

    /// <summary>
    /// The export / import was completed.
    /// </summary>
    Completed
}
