namespace MsSql.Mimic.Domain.Dtos.Export;

/// <summary>
/// Represents an exported table alias definition including its column aliases.
/// </summary>
public sealed class TableAliasExportDto
{
    /// <summary>
    /// Gets or sets the SQL Server name or instance associated with the alias.
    /// </summary>
    public required string Server { get; set; }

    /// <summary>
    /// Gets or sets the database name associated with the alias.
    /// </summary>
    public required string Database { get; set; }

    /// <summary>
    /// Gets or sets the database schema containing the table.
    /// </summary>
    public required string Schema { get; set; }

    /// <summary>
    /// Gets or sets the original database table name.
    /// </summary>
    public required string TableName { get; set; }

    /// <summary>
    /// Gets or sets the C# class name to use for the generated table model.
    /// </summary>
    public required string ClassName { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether Entity Framework Core attributes should be generated.
    /// </summary>
    public bool UseEfCoreAttributes { get; set; }

    /// <summary>
    /// Gets or sets the exported column aliases for this table.
    /// </summary>
    public List<ColumnAliasExportDto> Columns { get; set; } = [];
}