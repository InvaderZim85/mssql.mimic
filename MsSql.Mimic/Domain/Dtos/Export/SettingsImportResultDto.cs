namespace MsSql.Mimic.Domain.Dtos.Export;

/// <summary>
/// Represents the result of a settings import operation.
/// </summary>
public sealed class SettingsImportResultDto
{
    /// <summary>
    /// Gets or sets the number of created SQL connection profiles.
    /// </summary>
    public int CreatedConnections { get; set; }

    /// <summary>
    /// Gets or sets the number of updated SQL connection profiles.
    /// </summary>
    public int UpdatedConnections { get; set; }

    /// <summary>
    /// Gets or sets the number of created table aliases.
    /// </summary>
    public int CreatedTableAliases { get; set; }

    /// <summary>
    /// Gets or sets the number of updated table aliases.
    /// </summary>
    public int UpdatedTableAliases { get; set; }

    /// <summary>
    /// Gets or sets the number of created column aliases.
    /// </summary>
    public int CreatedColumnAliases { get; set; }

    /// <summary>
    /// Gets or sets the number of updated column aliases.
    /// </summary>
    public int UpdatedColumnAliases { get; set; }

    /// <summary>
    /// Gets or sets the number of removed column aliases.
    /// </summary>
    public int RemovedColumnAliases { get; set; }
}