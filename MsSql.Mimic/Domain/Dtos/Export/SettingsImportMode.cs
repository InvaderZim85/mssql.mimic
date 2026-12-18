namespace MsSql.Mimic.Domain.Dtos.Export;

/// <summary>
/// Defines how imported settings should be applied to existing persisted settings.
/// </summary>
public enum SettingsImportMode
{
    /// <summary>
    /// Existing settings are kept and matching entries are updated.
    /// </summary>
    Merge = 0,

    /// <summary>
    /// Existing settings are deleted before importing the exported settings.
    /// </summary>
    Replace = 1
}