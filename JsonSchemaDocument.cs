// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Zaiets.JsonSchema.Net;

/// <summary>
/// Represents a JSON Schema document. Supports Draft 7 and Draft 2020-12.
/// Serializes cleanly to JSON via <see cref="ToJson"/> or <c>JsonSerializer</c>.
/// </summary>
public sealed class JsonSchemaDocument
{
    private static readonly JsonSerializerOptions s_indented = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private static readonly JsonSerializerOptions s_compact = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("$schema")]
    public string? SchemaVersion { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("$id")]
    public string? Id { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("$ref")]
    public string? Ref { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("$defs")]
    public Dictionary<string, JsonSchemaDocument>? Definitions { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>
    /// The JSON type keyword. Assign a <see cref="JsonValue"/> for a single type
    /// (e.g. <c>JsonValue.Create("string")</c>) or a <see cref="JsonArray"/> for multiple
    /// (e.g. <c>new JsonArray("string", "null")</c>).
    /// Use <see cref="JsonSchemaBuilder"/> for a fluent alternative.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("type")]
    public JsonNode? Type { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("format")]
    public string? Format { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("properties")]
    public Dictionary<string, JsonSchemaDocument>? Properties { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("required")]
    public List<string>? Required { get; set; }

    /// <summary>
    /// Use <c>JsonValue.Create(false)</c> to disallow additional properties,
    /// or assign a <see cref="JsonSchemaDocument"/> serialized via
    /// <c>JsonSerializer.SerializeToNode(schema)</c>.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("additionalProperties")]
    public JsonNode? AdditionalProperties { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("items")]
    public JsonSchemaDocument? Items { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("enum")]
    public List<JsonNode?>? Enum { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("const")]
    public JsonNode? Const { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("default")]
    public JsonNode? Default { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("examples")]
    public List<JsonNode?>? Examples { get; set; }

    // ── String constraints ──────────────────────────────────────────────────

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("minLength")]
    public int? MinLength { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("maxLength")]
    public int? MaxLength { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("pattern")]
    public string? Pattern { get; set; }

    // ── Numeric constraints ─────────────────────────────────────────────────

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("minimum")]
    public double? Minimum { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("maximum")]
    public double? Maximum { get; set; }

    /// <summary>Draft 7: boolean. Draft 2020-12: number.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("exclusiveMinimum")]
    public JsonNode? ExclusiveMinimum { get; set; }

    /// <summary>Draft 7: boolean. Draft 2020-12: number.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("exclusiveMaximum")]
    public JsonNode? ExclusiveMaximum { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("multipleOf")]
    public double? MultipleOf { get; set; }

    // ── Array constraints ───────────────────────────────────────────────────

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("minItems")]
    public int? MinItems { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("maxItems")]
    public int? MaxItems { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("uniqueItems")]
    public bool? UniqueItems { get; set; }

    // ── Object constraints ──────────────────────────────────────────────────

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("minProperties")]
    public int? MinProperties { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("maxProperties")]
    public int? MaxProperties { get; set; }

    // ── Composition keywords ────────────────────────────────────────────────

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("allOf")]
    public List<JsonSchemaDocument>? AllOf { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("anyOf")]
    public List<JsonSchemaDocument>? AnyOf { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("oneOf")]
    public List<JsonSchemaDocument>? OneOf { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("not")]
    public JsonSchemaDocument? Not { get; set; }

    // ── OpenAPI 3.x metadata (widely supported, not standard JSON Schema) ───

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("nullable")]
    public bool? Nullable { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("readOnly")]
    public bool? ReadOnly { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("writeOnly")]
    public bool? WriteOnly { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("deprecated")]
    public bool? Deprecated { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("externalDocs")]
    public ExternalDocumentation? ExternalDocs { get; set; }

    /// <summary>Custom extension data. Keys should use the "x-" prefix convention.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extensions { get; set; }

    // ── Serialization ───────────────────────────────────────────────────────

    /// <summary>Serializes this schema to a JSON string.</summary>
    public string ToJson(bool indented = true)
        => JsonSerializer.Serialize(this, indented ? s_indented : s_compact);

    /// <summary>Deserializes a JSON Schema from a JSON string.</summary>
    public static JsonSchemaDocument FromJson(string json)
        => JsonSerializer.Deserialize<JsonSchemaDocument>(json, s_indented)
           ?? throw new JsonException("Failed to deserialize JSON Schema document.");

    /// <summary>Deep-clones this schema via JSON round-trip.</summary>
    public JsonSchemaDocument Clone() => FromJson(ToJson(false));

    public override string ToString() => ToJson(true);
}

/// <summary>Represents an OpenAPI-style external documentation reference.</summary>
public sealed class ExternalDocumentation
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("url")]
    public required string Url { get; set; }
}
