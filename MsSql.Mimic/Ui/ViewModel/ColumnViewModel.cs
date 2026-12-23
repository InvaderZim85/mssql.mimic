using CommunityToolkit.Mvvm.ComponentModel;

using MsSql.Mimic.Domain.Models;

using ZimLabs.TableCreator.Attributes;

namespace MsSql.Mimic.Ui.ViewModel;

/// <summary>
/// Represents an observable view model for a database column used when configuring generated property metadata.
/// </summary>
/// <remarks>
/// Provides editable column metadata for the UI and supports conversion to and from a domain property definition.
/// </remarks>
public sealed partial class ColumnViewModel : ObservableObject
{
    /// <summary>
    /// Stores the maximum length defined for the column, or <see langword="null"/> when no maximum length is specified.
    /// </summary>
    private int? _maxLength;

    /// <summary>
    /// Stores the numeric precision for the column when applicable.
    /// </summary>
    private int? _precision;

    /// <summary>
    /// Stores the numeric or temporal scale associated with the column.
    /// </summary>
    private int? _scale;

    /// <summary>
    /// Stores the SQL data type associated with the column.
    /// </summary>
    private string _sqlDataType = string.Empty;

    /// <summary>
    /// Stores the fractional seconds precision defined for the date and time column, or <see langword="null"/> when no precision is specified.
    /// </summary>
    private int? _dateTimePrecision;
    
    /// <summary>
    /// Gets or sets a value indicating whether the column is included.
    /// </summary>
    [ObservableProperty]
    [IgnoreProperty]
    public partial bool IsIncluded { get; set; } = true;

    /// <summary>
    /// Gets or sets the name of the database column.
    /// </summary>
    [ObservableProperty]
    [Appearance("Column")]
    public partial string ColumnName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name of the generated property for the column.
    /// </summary>
    [ObservableProperty]
    [Appearance("Property")]
    public partial string PropertyName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the C# type name used for the generated property.
    /// </summary>
    [ObservableProperty]
    [Appearance("C# Type")]
    public partial string CSharpTypeName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the column allows null values.
    /// </summary>
    [ObservableProperty]
    [Appearance("Nullable")]
    public partial bool IsNullable { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the column is part of the primary key.
    /// </summary>
    [ObservableProperty]
    [Appearance("PK")]
    public partial bool IsPrimaryKey { get; set; }

    /// <summary>
    /// Gets or sets the maximum length defined for the column, or <see langword="null"/> when no maximum length is specified.
    /// </summary>
    [ObservableProperty]
    public partial int? MaxLength { get; set; }

    /// <summary>
    /// Gets or sets the numeric precision of the column.
    /// </summary>
    [ObservableProperty]
    public partial int? Precision { get; set; }

    /// <summary>
    /// Gets or sets the numeric scale of the column.
    /// </summary>
    [ObservableProperty]
    public partial int? Scale { get; set; }

    [ObservableProperty]
    public partial string Size { get; set; } = string.Empty;
    
    /// <summary>
    /// Gets or sets a value indicating whether the column is a row version column.
    /// </summary>
    [ObservableProperty]
    [Appearance("Rowversion")]
    public partial bool IsRowVersion { get; set; }
    
    /// <summary>
    /// Converts this column view model into a property definition.
    /// </summary>
    /// <returns>A property definition populated with the column metadata from this view model.</returns>
    public PropertyDefinition ToPropertyDefinition()
    {
        return new PropertyDefinition
        {
            ColumnName = ColumnName,
            PropertyName = PropertyName,
            CSharpTypeName = CSharpTypeName,
            SqlDataType = _sqlDataType,
            IsNullable = IsNullable,
            IsPrimaryKey = IsPrimaryKey,
            MaxLength = _maxLength,
            Precision = _precision,
            Scale = _scale,
            DateTimePrecision = _dateTimePrecision,
            IsRowVersion = IsRowVersion
        };
    }

    /// <summary>
    /// Sets the size-related values for this column from the specified property definition.
    /// </summary>
    /// <param name="property">The property definition containing SQL type, length, precision, and scale metadata.</param>
    private void SetSizeValue(PropertyDefinition property)
    {
        _maxLength = property.MaxLength;
        _precision = property.Precision;
        _scale = property.Scale;
        _dateTimePrecision = property.DateTimePrecision;
        _sqlDataType = property.SqlDataType;

        Size = "-";
        
        if (!_maxLength.HasValue && !_precision.HasValue && !_scale.HasValue && !_dateTimePrecision.HasValue)
            return;

        var dataType = property.SqlDataType.ToLowerInvariant();

        Size = dataType switch
        {
            "char" or "varchar" or "binary" or "varbinary" or "nchar" or "nvarchar" =>
                _maxLength switch
                {
                    -1 => "MAX",
                    > 0 => _maxLength.Value.ToString(),
                    _ => "-"
                },

            "decimal" or "numeric" =>
                _precision.HasValue && _scale.HasValue
                    ? $"{_precision.Value}, {_scale.Value}"
                    : "-",

            "datetime2" or "datetimeoffset" or "time" =>
                _dateTimePrecision.HasValue
                    ? _dateTimePrecision.Value.ToString()
                    : "-",
            _ => "-"
        };
    }

    /// <summary>
    /// Creates a column view model from the specified property definition.
    /// </summary>
    /// <param name="property">The property definition containing the column metadata to copy.</param>
    /// <returns>A column view model populated with values from the specified property definition.</returns>
    public static ColumnViewModel FromPropertyDefinition(PropertyDefinition property)
    {
        var columnViewModel = new ColumnViewModel
        {
            ColumnName = property.ColumnName,
            PropertyName = property.PropertyName,
            CSharpTypeName = property.CSharpTypeName,
            IsNullable = property.IsNullable,
            IsPrimaryKey = property.IsPrimaryKey,
            IsRowVersion = property.IsRowVersion
        };

        columnViewModel.SetSizeValue(property);

        return columnViewModel;
    }
}