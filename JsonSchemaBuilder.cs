// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Zaiets.JsonSchema.Net;

/// <summary>
/// Fluent builder for constructing <see cref="JsonSchemaDocument"/> instances programmatically.
/// </summary>
/// <example>
/// <code>
/// var schema = JsonSchemaBuilder.New()
///     .ObjectType()
///     .Title("User")
///     .Property("name", JsonSchemaBuilder.StringType(b => b.MinLength(1).MaxLength(100)), required: true)
///     .Property("email", JsonSchemaBuilder.StringType(b => b.Format(SchemaFormats.Email)), required: true)
///     .Property("age", JsonSchemaBuilder.IntegerType(b => b.Minimum(0).Maximum(150)))
///     .NoAdditionalProperties()
///     .Build();
/// </code>
/// </example>
public sealed class JsonSchemaBuilder
{
    private readonly JsonSchemaDocument _schema = new();

    private JsonSchemaBuilder() { }

    /// <summary>Creates a new empty builder.</summary>
    public static JsonSchemaBuilder New() => new();

    // ── Core keywords ───────────────────────────────────────────────────────

    public JsonSchemaBuilder SchemaVersion(JsonSchemaVersion version)
    {
        _schema.SchemaVersion = version.ToSchemaUri();
        return this;
    }

    public JsonSchemaBuilder Id(string id) { _schema.Id = id; return this; }
    public JsonSchemaBuilder Title(string title) { _schema.Title = title; return this; }
    public JsonSchemaBuilder Description(string description) { _schema.Description = description; return this; }
    public JsonSchemaBuilder Format(string format) { _schema.Format = format; return this; }

    /// <summary>Sets the type to a single JSON Schema type string (e.g. "string", "object").</summary>
    public JsonSchemaBuilder Type(string type) { _schema.Type = JsonValue.Create(type); return this; }

    /// <summary>Sets multiple types (e.g. ["string", "null"] for nullable in 2020-12).</summary>
    public JsonSchemaBuilder Types(params string[] types)
    {
        _schema.Type = types.Length == 1
            ? (JsonNode)JsonValue.Create(types[0])!
            : new JsonArray(types.Select(t => (JsonNode?)JsonValue.Create(t)).ToArray());
        return this;
    }

    public JsonSchemaBuilder ObjectType() => Type(SchemaTypes.Object);
    public JsonSchemaBuilder StringType() => Type(SchemaTypes.String);
    public JsonSchemaBuilder IntegerType() => Type(SchemaTypes.Integer);
    public JsonSchemaBuilder NumberType() => Type(SchemaTypes.Number);
    public JsonSchemaBuilder BooleanType() => Type(SchemaTypes.Boolean);
    public JsonSchemaBuilder ArrayType() => Type(SchemaTypes.Array);
    public JsonSchemaBuilder NullType() => Type(SchemaTypes.Null);

    // ── Property management ─────────────────────────────────────────────────

    public JsonSchemaBuilder Property(string name, JsonSchemaDocument schema, bool required = false)
    {
        _schema.Properties ??= new Dictionary<string, JsonSchemaDocument>();
        _schema.Properties[name] = schema;
        if (required) Required(name);
        return this;
    }

    public JsonSchemaBuilder Property(string name, Action<JsonSchemaBuilder> configure, bool required = false)
    {
        var builder = New();
        configure(builder);
        return Property(name, builder.Build(), required);
    }

    public JsonSchemaBuilder Required(params string[] properties)
    {
        _schema.Required ??= [];
        foreach (var p in properties)
            if (!_schema.Required.Contains(p))
                _schema.Required.Add(p);
        return this;
    }

    public JsonSchemaBuilder NoAdditionalProperties()
    {
        _schema.AdditionalProperties = JsonValue.Create(false);
        return this;
    }

    public JsonSchemaBuilder AdditionalProperties(JsonSchemaDocument schema)
    {
        _schema.AdditionalProperties = JsonSerializer.SerializeToNode(schema);
        return this;
    }

    // ── String constraints ──────────────────────────────────────────────────

    public JsonSchemaBuilder MinLength(int min) { _schema.MinLength = min; return this; }
    public JsonSchemaBuilder MaxLength(int max) { _schema.MaxLength = max; return this; }
    public JsonSchemaBuilder Pattern(string pattern) { _schema.Pattern = pattern; return this; }

    // ── Numeric constraints ─────────────────────────────────────────────────

    public JsonSchemaBuilder Minimum(double min) { _schema.Minimum = min; return this; }
    public JsonSchemaBuilder Maximum(double max) { _schema.Maximum = max; return this; }
    public JsonSchemaBuilder MultipleOf(double value) { _schema.MultipleOf = value; return this; }

    /// <summary>Sets exclusiveMinimum as a number (Draft 2020-12 semantics).</summary>
    public JsonSchemaBuilder ExclusiveMinimum(double min)
    {
        _schema.ExclusiveMinimum = JsonValue.Create(min);
        return this;
    }

    /// <summary>Sets exclusiveMaximum as a number (Draft 2020-12 semantics).</summary>
    public JsonSchemaBuilder ExclusiveMaximum(double max)
    {
        _schema.ExclusiveMaximum = JsonValue.Create(max);
        return this;
    }

    // ── Array constraints ───────────────────────────────────────────────────

    public JsonSchemaBuilder Items(JsonSchemaDocument items) { _schema.Items = items; return this; }

    public JsonSchemaBuilder Items(Action<JsonSchemaBuilder> configure)
    {
        var b = New();
        configure(b);
        _schema.Items = b.Build();
        return this;
    }

    public JsonSchemaBuilder MinItems(int min) { _schema.MinItems = min; return this; }
    public JsonSchemaBuilder MaxItems(int max) { _schema.MaxItems = max; return this; }
    public JsonSchemaBuilder UniqueItems(bool unique = true) { _schema.UniqueItems = unique; return this; }

    // ── Enum / Const ────────────────────────────────────────────────────────

    public JsonSchemaBuilder Enum(params object?[] values)
    {
        _schema.Enum = values.Select(v => v is null
            ? null
            : (JsonNode?)JsonValue.Create(v.ToString())).ToList();
        return this;
    }

    public JsonSchemaBuilder Const(object? value)
    {
        _schema.Const = value is null ? null : JsonValue.Create(value.ToString());
        return this;
    }

    // ── Composition ─────────────────────────────────────────────────────────

    public JsonSchemaBuilder AllOf(params JsonSchemaDocument[] schemas)
    {
        _schema.AllOf = [.. schemas];
        return this;
    }

    public JsonSchemaBuilder AnyOf(params JsonSchemaDocument[] schemas)
    {
        _schema.AnyOf = [.. schemas];
        return this;
    }

    public JsonSchemaBuilder OneOf(params JsonSchemaDocument[] schemas)
    {
        _schema.OneOf = [.. schemas];
        return this;
    }

    public JsonSchemaBuilder Not(JsonSchemaDocument schema) { _schema.Not = schema; return this; }

    // ── OpenAPI metadata ────────────────────────────────────────────────────

    public JsonSchemaBuilder Nullable(bool nullable = true) { _schema.Nullable = nullable; return this; }
    public JsonSchemaBuilder ReadOnly(bool readOnly = true) { _schema.ReadOnly = readOnly; return this; }
    public JsonSchemaBuilder WriteOnly(bool writeOnly = true) { _schema.WriteOnly = writeOnly; return this; }
    public JsonSchemaBuilder Deprecated(bool deprecated = true) { _schema.Deprecated = deprecated; return this; }

    public JsonSchemaBuilder ExternalDocs(string url, string? description = null)
    {
        _schema.ExternalDocs = new ExternalDocumentation { Url = url, Description = description };
        return this;
    }

    /// <summary>Builds and returns the completed <see cref="JsonSchemaDocument"/>.</summary>
    public JsonSchemaDocument Build() => _schema;

    // ── Static convenience factories ─────────────────────────────────────────

    public static JsonSchemaDocument String(Action<JsonSchemaBuilder>? configure = null)
        => Configure(New().StringType(), configure);

    public static JsonSchemaDocument Integer(Action<JsonSchemaBuilder>? configure = null)
        => Configure(New().IntegerType(), configure);

    public static JsonSchemaDocument Number(Action<JsonSchemaBuilder>? configure = null)
        => Configure(New().NumberType(), configure);

    public static JsonSchemaDocument Boolean()
        => New().BooleanType().Build();

    public static JsonSchemaDocument Null()
        => New().NullType().Build();

    public static JsonSchemaDocument Array(JsonSchemaDocument items, Action<JsonSchemaBuilder>? configure = null)
    {
        var b = New().ArrayType().Items(items);
        configure?.Invoke(b);
        return b.Build();
    }

    public static JsonSchemaDocument Object(Action<JsonSchemaBuilder>? configure = null)
        => Configure(New().ObjectType(), configure);

    private static JsonSchemaDocument Configure(JsonSchemaBuilder builder, Action<JsonSchemaBuilder>? configure)
    {
        configure?.Invoke(builder);
        return builder.Build();
    }
}
