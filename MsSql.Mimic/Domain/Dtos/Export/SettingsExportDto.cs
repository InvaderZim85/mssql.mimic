namespace MsSql.Mimic.Domain.Dtos.Export;

/// <summary>
/// Represents a complete export file containing saved SQL connection profiles and table alias metadata.
/// </summary>
public sealed class SettingsExportDto
{
    /// <summary>
    /// Gets or sets the export schema version.
    /// </summary>
    public int SchemaVersion { get; set; } = 1;

    /// <summary>
    /// Gets or sets the UTC date and time when the export was created.
    /// </summary>
    public DateTime ExportedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the exported SQL connection profiles.
    /// </summary>
    public List<ConnectionExportDto> Connections { get; set; } = [];

    /// <summary>
    /// Gets or sets the exported table aliases including their column aliases.
    /// </summary>
    public List<TableAliasExportDto> TableAliases { get; set; } = [];
}