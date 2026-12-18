namespace MsSql.Mimic.Domain.Dtos.Export;

/// <summary>
/// Represents an exported column alias definition.
/// </summary>
public sealed class ColumnAliasExportDto
{
    /// <summary>
    /// Gets or sets the original database column name.
    /// </summary>
    public required string ColumnName { get; set; }

    /// <summary>
    /// Gets or sets the C# property name to use for the generated model property.
    /// </summary>
    public required string PropertyName { get; set; }
}