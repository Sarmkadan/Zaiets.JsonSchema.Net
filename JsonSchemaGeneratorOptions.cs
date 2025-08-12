// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

namespace Zaiets.JsonSchema.Net;

/// <summary>
/// Controls how <see cref="JsonSchemaGenerator"/> produces JSON Schema documents.
/// </summary>
public sealed class JsonSchemaGeneratorOptions
{
    /// <summary>Default options: Draft 7, camelCase, nullable via anyOf.</summary>
    public static readonly JsonSchemaGeneratorOptions Default = new();

    /// <summary>JSON Schema specification version to target. Default: Draft7.</summary>
    public JsonSchemaVersion SchemaVersion { get; init; } = JsonSchemaVersion.Draft7;

    /// <summary>
    /// When <c>true</c>, the root schema includes the <c>$schema</c> URI.
    /// Disable when embedding in OpenAPI documents.
    /// </summary>
    public bool IncludeSchemaVersion { get; init; } = true;

    /// <summary>
    /// When <c>true</c>, types with XML doc comments get their text mapped to <c>description</c>.
    /// Currently reads from <see cref="SchemaDescriptionAttribute"/> and DataAnnotations Display.
    /// </summary>
    public bool IncludeDescriptions { get; init; } = true;

    /// <summary>
    /// When <c>true</c>, the type name is included as <c>title</c> on generated object schemas.
    /// </summary>
    public bool IncludeTypeTitles { get; init; } = true;

    /// <summary>
    /// When <c>true</c>, nullable types use OpenAPI 3.0 <c>nullable: true</c> instead of
    /// JSON Schema <c>anyOf [{…}, {type: "null"}]</c>.
    /// </summary>
    public bool UseOpenApiNullable { get; init; } = false;

    /// <summary>
    /// When <c>true</c>, enums are serialized as their string names.
    /// When <c>false</c>, enums are serialized as integers.
    /// </summary>
    public bool UseStringEnums { get; init; } = false;

    /// <summary>
    /// When <c>true</c>, a readable comma-separated list of enum values is added to the <c>description</c>.
    /// </summary>
    public bool AnnotateEnumValues { get; init; } = true;

    /// <summary>
    /// When <c>false</c>, generated object schemas include <c>additionalProperties: false</c>.
    /// </summary>
    public bool AllowAdditionalProperties { get; init; } = true;

    /// <summary>
    /// Optional transform applied to each property name before it appears in the schema.
    /// By default, property names are camelCased unless a <c>[JsonPropertyName]</c> attribute is present.
    /// </summary>
    public Func<string, string>? PropertyNameTransformer { get; init; }

    // ── Pre-built presets ───────────────────────────────────────────────────

    /// <summary>
    /// Preset for embedding schemas in OpenAPI 3.0 documents.
    /// Disables the $schema header and uses <c>nullable: true</c>.
    /// </summary>
    public static JsonSchemaGeneratorOptions ForOpenApi30() => new()
    {
        SchemaVersion = JsonSchemaVersion.Draft7,
        IncludeSchemaVersion = false,
        UseOpenApiNullable = true,
        UseStringEnums = true,
        IncludeTypeTitles = true,
    };

    /// <summary>
    /// Preset for OpenAPI 3.1, which natively uses JSON Schema 2020-12.
    /// </summary>
    public static JsonSchemaGeneratorOptions ForOpenApi31() => new()
    {
        SchemaVersion = JsonSchemaVersion.Draft202012,
        IncludeSchemaVersion = false,
        UseOpenApiNullable = false,
        UseStringEnums = true,
        IncludeTypeTitles = true,
    };

    /// <summary>
    /// Strict preset: no additional properties allowed, all non-nullable fields are required.
    /// </summary>
    public static JsonSchemaGeneratorOptions Strict() => new()
    {
        AllowAdditionalProperties = false,
        IncludeTypeTitles = true,
    };
}
