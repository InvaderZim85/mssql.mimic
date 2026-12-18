using System.Text.Json;

namespace MsSql.Mimic.Application.Serialization;

/// <summary>
/// Provides predefined JSON serialization option sets for the application.
/// </summary>
/// <remarks>
/// Use this type as a central location for commonly reused <see cref="System.Text.Json.JsonSerializerOptions" />
/// configurations to keep JSON serialization behavior consistent across the codebase.
/// </remarks>
internal static class JsonOptions
{
    /// <summary>
    /// Provides JSON serializer options configured to write formatted, indented JSON output.
    /// </summary>
    public static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true
    };
}