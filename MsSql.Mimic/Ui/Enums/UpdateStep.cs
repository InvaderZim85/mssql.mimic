namespace MsSql.Mimic.Ui.Enums;

/// <summary>
/// The steps of the update window.
/// </summary>
public enum UpdateStep
{
    /// <summary>
    /// A new version is available (download / later / skip).
    /// </summary>
    Available,

    /// <summary>
    /// The setup is being downloaded.
    /// </summary>
    Downloading,

    /// <summary>
    /// The setup was downloaded (install now / later).
    /// </summary>
    Downloaded,

    /// <summary>
    /// The download failed.
    /// </summary>
    Failed
}
