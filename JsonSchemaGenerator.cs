// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Zaiets.JsonSchema.Net;

/// <summary>
/// Generates <see cref="JsonSchemaDocument"/> instances from CLR types using reflection.
/// Reads <see cref="System.ComponentModel.DataAnnotations"/> attributes and the custom
/// <c>Schema*</c> attributes defined in this library.
/// </summary>
public sealed class JsonSchemaGenerator
{
    /// <summary>A shared instance with default options. Suitable for most use-cases.</summary>
    public static readonly JsonSchemaGenerator Default = new();

    private readonly JsonSchemaGeneratorOptions _options;
    private readonly SchemaRegistry _registry;

    public JsonSchemaGenerator() : this(JsonSchemaGeneratorOptions.Default) { }

    public JsonSchemaGenerator(JsonSchemaGeneratorOptions options)
    {
        _options = options;
        _registry = new SchemaRegistry();
    }

    /// <summary>The registry used to cache generated schemas.</summary>
    public SchemaRegistry Registry => _registry;

    /// <summary>Generates a schema for <typeparamref name="T"/>.</summary>
    public JsonSchemaDocument Generate<T>() => Generate(typeof(T));

    /// <summary>Generates a schema for the supplied CLR type.</summary>
    public JsonSchemaDocument Generate(Type type)
    {
        if (_registry.TryGet(type, out var cached))
            return cached;

        var processing = new HashSet<Type>();
        var schema = GenerateCore(type, processing);

        if (_options.IncludeSchemaVersion)
            schema.SchemaVersion = _options.SchemaVersion.ToSchemaUri();

        _registry.Register(type, schema);
        return schema;
    }

    // ── Core dispatch ───────────────────────────────────────────────────────

    private JsonSchemaDocument GenerateCore(Type type, HashSet<Type> processing)
    {
        // Unwrap Nullable<T>
        if (TypeInspector.IsNullableValueType(type, out var underlying))
            return WrapNullable(GenerateCore(underlying, processing));

        // Primitive / well-known type
        if (TypeInspector.TryGetPrimitive(type, out var schemaType, out var format))
            return new JsonSchemaDocument { Type = JsonValue.Create(schemaType), Format = format };

        // Enum
        if (type.IsEnum)
            return GenerateEnum(type);

        // Dictionary (check before IEnumerable — Dictionary<K,V> is also IEnumerable)
        if (TypeInspector.IsDictionaryLike(type, out _, out var valueType) && valueType is not null)
            return GenerateDictionary(valueType, processing);

        // Array / IEnumerable<T>
        if (TypeInspector.IsArrayLike(type))
            return GenerateArray(TypeInspector.GetArrayElementType(type), processing);

        // Complex object — guard against recursive types
        if (!processing.Add(type))
            return new JsonSchemaDocument { Type = JsonValue.Create(SchemaTypes.Object) };

        try
        {
            return GenerateObject(type, processing);
        }
        finally
        {
            processing.Remove(type);
        }
    }

    // ── Type handlers ───────────────────────────────────────────────────────

    private JsonSchemaDocument GenerateEnum(Type type)
    {
        var schema = new JsonSchemaDocument();

        if (_options.UseStringEnums)
        {
            schema.Type = JsonValue.Create(SchemaTypes.String);
            schema.Enum = Enum.GetNames(type)
                .Select(n => (JsonNode?)JsonValue.Create(n))
                .ToList();
        }
        else
        {
            schema.Type = JsonValue.Create(SchemaTypes.Integer);
            schema.Enum = Enum.GetValues(type)
                .Cast<object>()
                .Select(v => (JsonNode?)JsonValue.Create(Convert.ToInt64(v)))
                .ToList();
        }

        if (_options.AnnotateEnumValues)
        {
            var names = string.Join(", ", Enum.GetNames(type));
            schema.Description = $"One of: {names}";
        }

        return schema;
    }

    private JsonSchemaDocument GenerateArray(Type? elementType, HashSet<Type> processing)
    {
        var schema = new JsonSchemaDocument { Type = JsonValue.Create(SchemaTypes.Array) };

        if (elementType is not null && elementType != typeof(object))
            schema.Items = GenerateCore(elementType, processing);

        return schema;
    }

    private JsonSchemaDocument GenerateDictionary(Type valueType, HashSet<Type> processing)
    {
        var schema = new JsonSchemaDocument { Type = JsonValue.Create(SchemaTypes.Object) };

        if (valueType == typeof(object))
        {
            schema.AdditionalProperties = JsonValue.Create(true);
        }
        else
        {
            var valueSchema = GenerateCore(valueType, processing);
            schema.AdditionalProperties = JsonSerializer.SerializeToNode(valueSchema);
        }

        return schema;
    }

    private JsonSchemaDocument GenerateObject(Type type, HashSet<Type> processing)
    {
        var schema = new JsonSchemaDocument
        {
            Type = JsonValue.Create(SchemaTypes.Object),
            Properties = new Dictionary<string, JsonSchemaDocument>(),
        };

        // Class-level attributes
        if (type.GetCustomAttribute<SchemaTitleAttribute>() is { } t)
            schema.Title = t.Title;
        else if (_options.IncludeTypeTitles)
            schema.Title = type.Name;

        if (type.GetCustomAttribute<SchemaDescriptionAttribute>() is { } d)
            schema.Description = d.Description;

        if (type.GetCustomAttribute<SchemaIdAttribute>() is { } id)
            schema.Id = id.Id;

        if (!_options.AllowAdditionalProperties)
            schema.AdditionalProperties = JsonValue.Create(false);

        var requiredList = new List<string>();

        foreach (var property in TypeInspector.GetSerializableProperties(type))
        {
            var propName = _options.PropertyNameTransformer is { } xform
                ? xform(TypeInspector.ResolvePropertyName(property))
                : TypeInspector.ResolvePropertyName(property);

            var propSchema = GeneratePropertySchema(property, processing);
            schema.Properties[propName] = propSchema;

            if (IsRequired(property) && !IsNullable(property))
                requiredList.Add(propName);
        }

        if (requiredList.Count > 0)
            schema.Required = requiredList;

        return schema;
    }

    // ── Property schema ─────────────────────────────────────────────────────

    private JsonSchemaDocument GeneratePropertySchema(PropertyInfo property, HashSet<Type> processing)
    {
        var propType = property.PropertyType;
        bool isNullableValue = TypeInspector.IsNullableValueType(propType, out var underlying);
        bool isNullableRef = !propType.IsValueType && TypeInspector.IsNullableReferenceType(property);
        bool isNullable = isNullableValue || isNullableRef;

        var targetType = isNullableValue ? underlying : propType;
        var schema = GenerateCore(targetType, processing);

        ApplyPropertyAttributes(property, schema);
        ApplyDataAnnotations(property, schema);

        if (isNullable)
            schema = WrapNullable(schema);

        return schema;
    }

    private static void ApplyPropertyAttributes(PropertyInfo property, JsonSchemaDocument schema)
    {
        if (property.GetCustomAttribute<SchemaTitleAttribute>() is { } title)
            schema.Title = title.Title;

        if (property.GetCustomAttribute<SchemaDescriptionAttribute>() is { } desc)
            schema.Description = desc.Description;

        if (property.GetCustomAttribute<SchemaFormatAttribute>() is { } fmt)
            schema.Format = fmt.Format;

        if (property.GetCustomAttribute<SchemaPatternAttribute>() is { } pat)
            schema.Pattern = pat.Pattern;

        if (property.GetCustomAttribute<SchemaReadOnlyAttribute>() is not null)
            schema.ReadOnly = true;

        if (property.GetCustomAttribute<SchemaWriteOnlyAttribute>() is not null)
            schema.WriteOnly = true;

        if (property.GetCustomAttribute<SchemaDeprecatedAttribute>() is { } dep)
        {
            schema.Deprecated = true;
            if (dep.Message is { } msg && schema.Description is null)
                schema.Description = $"Deprecated: {msg}";
        }

        if (property.GetCustomAttribute<SchemaExampleAttribute>() is { } ex)
            schema.Examples = ex.Examples
                .Select(e => (JsonNode?)JsonValue.Create(e?.ToString()))
                .ToList();

        if (property.GetCustomAttribute<SchemaDefaultAttribute>() is { DefaultValue: not null } def)
            schema.Default = JsonValue.Create(def.DefaultValue.ToString());
    }

    private static void ApplyDataAnnotations(PropertyInfo property, JsonSchemaDocument schema)
    {
        if (property.GetCustomAttribute<MinLengthAttribute>() is { } minLen)
            schema.MinLength = minLen.Length;

        if (property.GetCustomAttribute<MaxLengthAttribute>() is { } maxLen)
            schema.MaxLength = maxLen.Length;

        if (property.GetCustomAttribute<StringLengthAttribute>() is { } strLen)
        {
            if (strLen.MinimumLength > 0) schema.MinLength = strLen.MinimumLength;
            schema.MaxLength = strLen.MaximumLength;
        }

        if (property.GetCustomAttribute<RangeAttribute>() is { } range)
        {
            schema.Minimum = Convert.ToDouble(range.Minimum);
            schema.Maximum = Convert.ToDouble(range.Maximum);
        }

        if (property.GetCustomAttribute<RegularExpressionAttribute>() is { } regex
            && schema.Pattern is null)
        {
            schema.Pattern = regex.Pattern;
        }

        if (property.GetCustomAttribute<EmailAddressAttribute>() is not null)
            schema.Format = SchemaFormats.Email;

        if (property.GetCustomAttribute<UrlAttribute>() is not null)
            schema.Format = SchemaFormats.Uri;

        if (property.GetCustomAttribute<PhoneAttribute>() is not null)
            schema.Format = SchemaFormats.Phone;
    }

    // ── Nullable wrapping ───────────────────────────────────────────────────

    private JsonSchemaDocument WrapNullable(JsonSchemaDocument inner)
    {
        // OpenAPI 3.0: mutate in place with nullable: true
        if (_options.UseOpenApiNullable)
        {
            inner.Nullable = true;
            return inner;
        }

        // Draft 2020-12: extend type array with "null"
        if (_options.SchemaVersion == JsonSchemaVersion.Draft202012 && inner.Type is not null)
        {
            inner.Type = new JsonArray(inner.Type.DeepClone(), JsonValue.Create(SchemaTypes.Null));
            return inner;
        }

        // Draft 7 default: anyOf [{schema}, {type: "null"}]
        return new JsonSchemaDocument
        {
            AnyOf =
            [
                inner,
                new JsonSchemaDocument { Type = JsonValue.Create(SchemaTypes.Null) },
            ],
        };
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private static bool IsRequired(PropertyInfo property)
        => property.GetCustomAttribute<RequiredAttribute>() is not null
           || (property.PropertyType.IsValueType
               && Nullable.GetUnderlyingType(property.PropertyType) is null);

    private static bool IsNullable(PropertyInfo property)
        => Nullable.GetUnderlyingType(property.PropertyType) is not null
           || (!property.PropertyType.IsValueType && TypeInspector.IsNullableReferenceType(property));
}
