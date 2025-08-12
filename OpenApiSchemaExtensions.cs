// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Zaiets.JsonSchema.Net;

/// <summary>
/// Extension methods for adapting <see cref="JsonSchemaDocument"/> instances for
/// use in OpenAPI 3.0 and 3.1 documents.
/// </summary>
public static class OpenApiSchemaExtensions
{
    /// <summary>
    /// Adds an <c>x-*</c> extension property to the schema.
    /// </summary>
    public static JsonSchemaDocument WithExtension(this JsonSchemaDocument schema, string key, object? value)
    {
        schema.Extensions ??= new Dictionary<string, JsonElement>();
        schema.Extensions[key] = JsonSerializer.SerializeToElement(value);
        return schema;
    }

    /// <summary>
    /// Adds an <c>x-example</c> extension with a single example value.
    /// </summary>
    public static JsonSchemaDocument WithExtensionExample(this JsonSchemaDocument schema, object? example)
        => schema.WithExtension("x-example", example);

    /// <summary>
    /// Adds an external documentation reference.
    /// </summary>
    public static JsonSchemaDocument WithExternalDocs(
        this JsonSchemaDocument schema, string url, string? description = null)
    {
        schema.ExternalDocs = new ExternalDocumentation { Url = url, Description = description };
        return schema;
    }

    /// <summary>
    /// Marks the schema as read-only (OpenAPI semantics).
    /// </summary>
    public static JsonSchemaDocument AsReadOnly(this JsonSchemaDocument schema)
    {
        schema.ReadOnly = true;
        return schema;
    }

    /// <summary>
    /// Marks the schema as write-only (e.g. password fields in OpenAPI).
    /// </summary>
    public static JsonSchemaDocument AsWriteOnly(this JsonSchemaDocument schema)
    {
        schema.WriteOnly = true;
        return schema;
    }

    /// <summary>
    /// Marks the schema element as deprecated.
    /// </summary>
    public static JsonSchemaDocument AsDeprecated(this JsonSchemaDocument schema, string? reason = null)
    {
        schema.Deprecated = true;
        if (reason is { } r && schema.Description is null)
            schema.Description = $"Deprecated: {r}";
        return schema;
    }

    /// <summary>
    /// Converts a Draft 7 schema that uses <c>anyOf: [{…}, {type:"null"}]</c>
    /// to OpenAPI 3.0 style <c>nullable: true</c> on the base schema.
    /// </summary>
    public static JsonSchemaDocument ToOpenApi30Nullable(this JsonSchemaDocument schema)
    {
        if (schema.AnyOf is { Count: 2 } anyOf)
        {
            var nullEntry = anyOf.FirstOrDefault(s => IsNullSchema(s));
            var baseEntry = anyOf.FirstOrDefault(s => !IsNullSchema(s));

            if (nullEntry is not null && baseEntry is not null)
            {
                baseEntry.Nullable = true;
                return baseEntry;
            }
        }

        // Draft 2020-12 type array style
        if (schema.Type is JsonArray typeArr)
        {
            var types = typeArr.Select(n => n?.GetValue<string>()).ToList();
            if (types.Contains(SchemaTypes.Null))
            {
                var remaining = types.Where(t => t != SchemaTypes.Null).ToArray();
                schema.Type = remaining.Length == 1
                    ? (JsonNode)JsonValue.Create(remaining[0])!
                    : new JsonArray(remaining.Select(t => (JsonNode?)JsonValue.Create(t)).ToArray());
                schema.Nullable = true;
                return schema;
            }
        }

        return schema;
    }

    /// <summary>
    /// Produces an OpenAPI 3.1-compatible schema from a Draft 7 schema by
    /// replacing <c>nullable: true</c> with a <c>type: ["T", "null"]</c> array
    /// and stripping the <c>$schema</c> keyword.
    /// </summary>
    public static JsonSchemaDocument ToOpenApi31(this JsonSchemaDocument schema)
    {
        schema.SchemaVersion = null;

        if (schema.Nullable == true && schema.Type is JsonValue singleType)
        {
            schema.Type = new JsonArray(singleType.DeepClone(), JsonValue.Create(SchemaTypes.Null));
            schema.Nullable = null;
        }

        if (schema.Properties is { } props)
            foreach (var (_, propSchema) in props)
                propSchema.ToOpenApi31();

        if (schema.Items is { } items)
            items.ToOpenApi31();

        return schema;
    }

    /// <summary>
    /// Strips the <c>$schema</c> root keyword so the schema can be embedded
    /// directly inside an OpenAPI document's <c>components/schemas</c> section.
    /// </summary>
    public static JsonSchemaDocument WithoutSchemaKeyword(this JsonSchemaDocument schema)
    {
        schema.SchemaVersion = null;
        return schema;
    }

    /// <summary>
    /// Adds an OpenAPI-style <c>discriminator</c> extension. Useful for polymorphic schemas.
    /// </summary>
    public static JsonSchemaDocument WithDiscriminator(this JsonSchemaDocument schema, string propertyName,
        Dictionary<string, string>? mapping = null)
    {
        var discriminator = new Dictionary<string, object?> { ["propertyName"] = propertyName };
        if (mapping is not null) discriminator["mapping"] = mapping;
        return schema.WithExtension("x-discriminator", discriminator);
    }

    private static bool IsNullSchema(JsonSchemaDocument s)
        => s.Type is JsonValue v && v.TryGetValue<string>(out var t) && t == SchemaTypes.Null;
}
