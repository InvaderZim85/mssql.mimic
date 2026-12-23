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
    /// Loads the number of locally stored connections, table aliases, and column aliases.
    /// </summary>
    /// <param name="ct">A cancellation token that can be used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the summary of the stored settings.</returns>
    public async Task<SettingsSummaryDto> LoadSummaryAsync(CancellationToken ct = default)
    {
        return new SettingsSummaryDto
        {
            Connections = await context.Connections.CountAsync(ct),
            ConnectionsWithSqlLogin = await context.Connections.CountAsync(connection => !connection.UseIntegratedSecurity, ct),
            TableAliases = await context.TableAliases.CountAsync(ct),
            ColumnAliases = await context.ColumnAliases.CountAsync(ct)
        };
    }

    /// <summary>
    /// Reads and validates a settings export file without importing it.
    /// </summary>
    /// <param name="filePath">The path to the settings export file.</param>
    /// <param name="ct">A cancellation token that can be used to cancel the read operation.</param>
    /// <returns>A task that represents the asynchronous read operation. The task result contains the content of the export file.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the file cannot be read or contains an unsupported export schema version.</exception>
    public async Task<SettingsExportDto> ReadAsync(string filePath, CancellationToken ct = default)
    {
        SettingsExportDto? dto;

        try
        {
            await using var stream = File.OpenRead(filePath);
            dto = await JsonSerializer.DeserializeAsync<SettingsExportDto>(stream, JsonOptions.Indented, ct);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("The file is not a valid MsSql.Mimic settings export.", ex);
        }

        if (dto is null)
            throw new InvalidOperationException("The import file could not be read.");

        if (dto.SchemaVersion != 1)
            throw new InvalidOperationException($"The export version {dto.SchemaVersion} is not supported.");

        return dto;
    }

    /// <summary>
    /// Imports settings from a JSON export file.
    /// </summary>
    /// <param name="filePath">The path to the settings export file to import.</param>
    /// <param name="mode">The mode which defines how the imported settings are applied to the existing settings.</param>
    /// <param name="ct">A cancellation token that can be used to cancel the import operation.</param>
    /// <returns>A task that represents the asynchronous import operation. The task result contains the import statistics.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the import file cannot be read or contains an unsupported export schema version.</exception>
    public async Task<SettingsImportResultDto> ImportAsync(string filePath, SettingsImportMode mode, CancellationToken ct = default)
    {
        var dto = await ReadAsync(filePath, ct);

        return await ImportAsync(dto, mode, ct);
    }

    /// <summary>
    /// Imports the specified, already read settings. All changes are applied in one transaction (all or nothing).
    /// </summary>
    /// <param name="dto">The content of the export file.</param>
    /// <param name="mode">The mode which defines how the imported settings are applied to the existing settings.</param>
    /// <param name="ct">A cancellation token that can be used to cancel the import operation.</param>
    /// <returns>A task that represents the asynchronous import operation. The task result contains the import statistics.</returns>
    public async Task<SettingsImportResultDto> ImportAsync(SettingsExportDto dto, SettingsImportMode mode, CancellationToken ct = default)
    {
        var result = new SettingsImportResultDto();

        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        try
        {
            if (mode == SettingsImportMode.Replace)
            {
                context.ColumnAliases.RemoveRange(context.ColumnAliases);
                context.TableAliases.RemoveRange(context.TableAliases);
                context.Connections.RemoveRange(context.Connections);

                await context.SaveChangesAsync(ct);
            }

            await ImportConnectionsAsync(dto.Connections, result, ct);
            await ImportTableAliasesAsync(dto.TableAliases, result, ct);

            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);

            // Discard the pending changes, otherwise they would be saved with the next "SaveChanges" of another service.
            context.ChangeTracker.Clear();
            throw;
        }

        return result;
    }

    /// <summary>
    /// Imports SQL Server connection profiles into the connection store, adding missing profiles and updating matching profiles without importing password data.
    /// </summary>
    /// <param name="connections">The exported connection profiles to import.</param>
    /// <param name="result">The import result which receives the statistics.</param>
    /// <param name="ct">A cancellation token that can be used to cancel the import operation.</param>
    /// <returns>A task that represents the asynchronous import operation.</returns>
    private async Task ImportConnectionsAsync(IReadOnlyCollection<ConnectionExportDto> connections, SettingsImportResultDto result, CancellationToken ct)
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

                result.CreatedConnections++;
            }
            else
            {
                existingConnection.TrustServerCertificate = exportedConnection.TrustServerCertificate;
                existingConnection.Encrypt = exportedConnection.Encrypt;
                existingConnection.ApplicationIntent = exportedConnection.ApplicationIntent;

                result.UpdatedConnections++;
            }
        }
    }

    /// <summary>
    /// Imports table alias definitions and their column aliases into the alias database, updating existing entries, adding new entries, and removing columns that are no longer present in the imported data.
    /// </summary>
    /// <param name="tableAliases">The exported table alias definitions to import.</param>
    /// <param name="result">The import result which receives the statistics.</param>
    /// <param name="ct">A cancellation token that can be used to cancel the import operation.</param>
    /// <returns>A task that represents the asynchronous import operation.</returns>
    private async Task ImportTableAliasesAsync(IReadOnlyCollection<TableAliasExportDto> tableAliases, SettingsImportResultDto result, CancellationToken ct)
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

                result.CreatedTableAliases++;
            }
            else
            {
                existingTable.ClassName = exportedTable.ClassName;
                existingTable.UseEfCoreAttributes = exportedTable.UseEfCoreAttributes;

                result.UpdatedTableAliases++;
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

                    result.CreatedColumnAliases++;
                }
                else
                {
                    existingColumn.PropertyName = exportedColumn.PropertyName;

                    result.UpdatedColumnAliases++;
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

            result.RemovedColumnAliases += removedColumns.Count;
        }
    }
}