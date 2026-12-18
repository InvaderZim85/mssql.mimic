namespace MsSql.Mimic.Domain.Dtos.Export;

/// <summary>
/// Represents an exported SQL Server connection profile without password data.
/// </summary>
public sealed class ConnectionExportDto
{
    /// <summary>
    /// Gets or sets the SQL Server name or instance.
    /// </summary>
    public required string Server { get; set; }

    /// <summary>
    /// Gets or sets the database name.
    /// </summary>
    public required string Database { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether integrated security is used.
    /// </summary>
    public bool UseIntegratedSecurity { get; set; }

    /// <summary>
    /// Gets or sets the SQL login username.
    /// Null when integrated security is used or no username was stored.
    /// </summary>
    public string? UserName { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the server certificate should be trusted.
    /// </summary>
    public bool TrustServerCertificate { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether encryption is enabled.
    /// </summary>
    public bool Encrypt { get; set; }

    /// <summary>
    /// Gets or sets the SQL connection application intent.
    /// Usually "ReadWrite" or "ReadOnly".
    /// </summary>
    public required string ApplicationIntent { get; set; }
}