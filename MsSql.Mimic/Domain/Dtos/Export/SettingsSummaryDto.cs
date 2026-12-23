namespace MsSql.Mimic.Domain.Dtos.Export;

/// <summary>
/// Represents the number of stored settings, either in the local database or in an export file.
/// </summary>
public sealed class SettingsSummaryDto
{
    /// <summary>
    /// Gets or sets the number of SQL connection profiles.
    /// </summary>
    public int Connections { get; init; }

    /// <summary>
    /// Gets or sets the number of connection profiles which use SQL authentication (their password is not part of an export).
    /// </summary>
    public int ConnectionsWithSqlLogin { get; init; }

    /// <summary>
    /// Gets or sets the number of table aliases.
    /// </summary>
    public int TableAliases { get; init; }

    /// <summary>
    /// Gets or sets the number of column aliases.
    /// </summary>
    public int ColumnAliases { get; init; }

    /// <summary>
    /// Gets a value indicating whether the summary contains no settings at all.
    /// </summary>
    public bool IsEmpty => Connections == 0 && TableAliases == 0 && ColumnAliases == 0;

    /// <summary>
    /// Creates the summary of the specified export file content.
    /// </summary>
    /// <param name="dto">The content of an export file.</param>
    /// <returns>The summary.</returns>
    public static SettingsSummaryDto FromExport(SettingsExportDto dto)
    {
        return new SettingsSummaryDto
        {
            Connections = dto.Connections.Count,
            ConnectionsWithSqlLogin = dto.Connections.Count(connection => !connection.UseIntegratedSecurity),
            TableAliases = dto.TableAliases.Count,
            ColumnAliases = dto.TableAliases.Sum(table => table.Columns.Count)
        };
    }
}
