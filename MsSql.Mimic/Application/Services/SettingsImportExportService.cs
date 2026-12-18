using Microsoft.EntityFrameworkCore;

using MsSql.Mimic.Application.Serialization;
using MsSql.Mimic.Domain.Dtos.Export;
using MsSql.Mimic.Infrastructure.Sqlite;
using MsSql.Mimic.Infrastructure.Sqlite.Entities;

using System.IO;
using System.Text.Json;

namespace MsSql.Mimic.Application.Services;

/// <summary>
/// Provides functionality for exporting application settings to a JSON file and importing settings from a JSON file.
/// </summary>
/// <param name="context">
/// The SQLite-backed database context used to read and persist connection, table alias, and column alias settings.
/// </param>
/// <remarks>
/// Handles settings related to saved database connections and alias mappings. Exported data includes schema version metadata and is written in a structured JSON format suitable for backup, transfer, or restoration.
/// </remarks>
public sealed class SettingsImportExportService(AliasDbContext context)
{
    /// <summary>
    /// Exports the current connection and table alias settings to a JSON file using the supported settings export schema.
    /// </summary>
    /// <param name="filePath">The path of the file to create or overwrite with the exported settings.</param>
    /// <param name="ct">A cancellation token that can be used to cancel the export operation.</param>
    /// <returns>A task that represents the asynchronous export operation.</returns>
    public async Task ExportAsync(string filePath, CancellationToken ct = default)
    {
        var dto = new SettingsExportDto
        {
            SchemaVersion = 1,
            ExportedAtUtc = DateTime.UtcNow,
            Connections = await context.Connections
                .AsNoTracking()
                .OrderBy(connection => connection.Server)
                .ThenBy(connection => connection.Database)
                .Select(connection => new ConnectionExportDto
                {
                    Server = connection.Server,
                    Database = connection.Database,
                    UseIntegratedSecurity = connection.UseIntegratedSecurity,
                    UserName = connection.UserName,
                    TrustServerCertificate = connection.TrustServerCertificate,
                    Encrypt = connection.Encrypt,
                    ApplicationIntent = connection.ApplicationIntent
                })
                .ToListAsync(ct),
            TableAliases = await context.TableAliases
                .AsNoTracking()
                .Include(table => table.Columns)
                .OrderBy(table => table.Server)
                .ThenBy(table => table.Database)
                .ThenBy(table => table.Schema)
                .ThenBy(table => table.TableName)
                .Select(table => new TableAliasExportDto
                {
                    Server = table.Server,
                    Database = table.Database,
                    Schema = table.Schema,
                    TableName = table.TableName,
                    ClassName = table.ClassName,
                    UseEfCoreAttributes = table.UseEfCoreAttributes,
                    Columns = table.Columns
                        .OrderBy(column => column.ColumnName)
                        .Select(column => new ColumnAliasExportDto
                        {
                            ColumnName = column.ColumnName,
                            PropertyName = column.PropertyName
                        }).ToList()
                }).ToListAsync(ct)
        };

        await using var stream = File.Create(filePath);

        await JsonSerializer.SerializeAsync(stream, dto, JsonOptions.Indented, ct);
    }

    /// <summary>
    /// Imports settings from a JSON export file, validating the export schema and optionally removing existing settings before applying the import.
    /// </summary>
    /// <param name="filePath">The path to the settings export file to import.</param>
    /// <param name="replaceExisting">A value indicating whether existing connections and aliases should be removed before importing the settings.</param>
    /// <param name="ct">A cancellation token that can be used to cancel the import operation.</param>
    /// <returns>A task that represents the asynchronous import operation.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the import file cannot be read or contains an unsupported export schema version.</exception>
    public async Task ImportAsync(string filePath, bool replaceExisting, CancellationToken ct = default)
    {
        await using var stream = File.OpenRead(filePath);

        var dto = await JsonSerializer.DeserializeAsync<SettingsExportDto>(stream, JsonOptions.Indented, ct);

        if (dto is null)
            throw new InvalidOperationException("The import file could not be read.");

        if (dto.SchemaVersion != 1)
            throw new InvalidOperationException($"The export version {dto.SchemaVersion} is not supported.");

        if (replaceExisting)
        {
            context.ColumnAliases.RemoveRange(context.ColumnAliases);
            context.TableAliases.RemoveRange(context.TableAliases);
            context.Connections.RemoveRange(context.Connections);

            await context.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// Imports SQL Server connection profiles into the connection store, adding missing profiles and updating matching profiles without importing password data.
    /// </summary>
    /// <param name="connections">The exported connection profiles to import.</param>
    /// <param name="ct">A cancellation token that can be used to cancel the import operation.</param>
    /// <returns>A task that represents the asynchronous import operation.</returns>
    private async Task ImportConnectionsAsync(IReadOnlyCollection<ConnectionExportDto> connections, CancellationToken ct)
    {
        foreach (var exportedConnection in connections)
        {
            var existingConnection = await context.Connections.SingleOrDefaultAsync(connection =>
                connection.Server == exportedConnection.Server &&
                connection.Database == exportedConnection.Database &&
                connection.UseIntegratedSecurity == exportedConnection.UseIntegratedSecurity &&
                connection.UserName == exportedConnection.UserName, ct);

            if (existingConnection is null)
            {
                context.Connections.Add(new ConnectionEntity
                {
                    Server = exportedConnection.Server,
                    Database = exportedConnection.Database,
                    UseIntegratedSecurity = exportedConnection.UseIntegratedSecurity,
                    UserName = exportedConnection.UserName,
                    ProtectedPassword = null,
                    TrustServerCertificate = exportedConnection.TrustServerCertificate,
                    Encrypt = exportedConnection.Encrypt,
                    ApplicationIntent = exportedConnection.ApplicationIntent,
                    LastUsedAtUtc = DateTime.UtcNow
                });
            }
            else
            {
                existingConnection.TrustServerCertificate = exportedConnection.TrustServerCertificate;
                existingConnection.Encrypt = exportedConnection.Encrypt;
                existingConnection.ApplicationIntent = exportedConnection.ApplicationIntent;
            }
        }
    }

    /// <summary>
    /// Imports table alias definitions and their column aliases into the alias database, updating existing entries, adding new entries, and removing columns that are no longer present in the imported data.
    /// </summary>
    /// <param name="tableAliases">The exported table alias definitions to import.</param>
    /// <param name="ct">A cancellation token that can be used to cancel the import operation.</param>
    /// <returns>A task that represents the asynchronous import operation.</returns>
    private async Task ImportTableAliasesAsync(IReadOnlyCollection<TableAliasExportDto> tableAliases, CancellationToken ct)
    {
        foreach (var exportedTable in tableAliases)
        {
            var existingTable = await context.TableAliases
                .Include(table => table.Columns)
                .SingleOrDefaultAsync(table =>
                    table.Server == exportedTable.Server &&
                    table.Database == exportedTable.Database &&
                    table.Schema == exportedTable.Schema &&
                    table.TableName == exportedTable.TableName,
                    ct);

            if (existingTable is null)
            {
                existingTable = new TableAliasEntity
                {
                    Server = exportedTable.Server,
                    Database = exportedTable.Database,
                    Schema = exportedTable.Schema,
                    TableName = exportedTable.TableName,
                    ClassName = exportedTable.ClassName,
                    UseEfCoreAttributes = exportedTable.UseEfCoreAttributes
                };

                context.TableAliases.Add(existingTable);
            }
            else
            {
                existingTable.ClassName = exportedTable.ClassName;
                existingTable.UseEfCoreAttributes = exportedTable.UseEfCoreAttributes;
            }

            foreach (var exportedColumn in exportedTable.Columns)
            {
                var existingColumn = existingTable.Columns
                    .SingleOrDefault(column => column.ColumnName == exportedColumn.ColumnName);

                if (existingColumn is null)
                {
                    existingTable.Columns.Add(new ColumnAliasEntity
                    {
                        ColumnName = exportedColumn.ColumnName,
                        PropertyName = exportedColumn.PropertyName
                    });
                }
                else
                {
                    existingColumn.PropertyName = exportedColumn.PropertyName;
                }
            }

            var exportedColumnNames = exportedTable.Columns
                .Select(column => column.ColumnName)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var removedColumns = existingTable.Columns
                .Where(column => !exportedColumnNames.Contains(column.ColumnName))
                .ToList();

            foreach (var removedColumn in removedColumns)
                existingTable.Columns.Remove(removedColumn);
        }
    }
}