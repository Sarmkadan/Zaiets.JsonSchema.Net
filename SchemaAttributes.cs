// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

namespace Zaiets.JsonSchema.Net;

/// <summary>
/// Excludes a property or type from JSON Schema generation.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SchemaIgnoreAttribute : Attribute { }

/// <summary>
/// Sets the <c>title</c> keyword on the generated schema.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SchemaTitleAttribute : Attribute
{
    public SchemaTitleAttribute(string title) => Title = title;
    public string Title { get; }
}

/// <summary>
/// Sets the <c>description</c> keyword on the generated schema.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SchemaDescriptionAttribute : Attribute
{
    public SchemaDescriptionAttribute(string description) => Description = description;
    public string Description { get; }
}

/// <summary>
/// Overrides the <c>format</c> keyword on the generated schema.
/// Use <see cref="SchemaFormats"/> constants for well-known values.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SchemaFormatAttribute : Attribute
{
    public SchemaFormatAttribute(string format) => Format = format;
    public string Format { get; }
}

/// <summary>
/// Adds <c>examples</c> to the generated schema. Values must be JSON-serializable primitives.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SchemaExampleAttribute : Attribute
{
    public SchemaExampleAttribute(params object[] examples) => Examples = examples;
    public object[] Examples { get; }
}

/// <summary>
/// Sets the <c>default</c> keyword on the generated schema.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SchemaDefaultAttribute : Attribute
{
    public SchemaDefaultAttribute(object? defaultValue) => DefaultValue = defaultValue;
    public object? DefaultValue { get; }
}

/// <summary>
/// Marks a property as <c>readOnly: true</c> in the generated schema.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SchemaReadOnlyAttribute : Attribute { }

/// <summary>
/// Marks a property as <c>writeOnly: true</c> in the generated schema (e.g. passwords).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SchemaWriteOnlyAttribute : Attribute { }

/// <summary>
/// Marks a property or type as <c>deprecated: true</c> in the generated schema.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SchemaDeprecatedAttribute : Attribute
{
    public SchemaDeprecatedAttribute(string? message = null) => Message = message;

    /// <summary>Optional deprecation message (stored in the description when set).</summary>
    public string? Message { get; }
}

/// <summary>
/// Sets the <c>$id</c> keyword on a type's generated schema.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
public sealed class SchemaIdAttribute : Attribute
{
    public SchemaIdAttribute(string id) => Id = id;
    public string Id { get; }
}

/// <summary>
/// Overrides the <c>pattern</c> keyword on the generated schema.
/// Takes precedence over <see cref="System.ComponentModel.DataAnnotations.RegularExpressionAttribute"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SchemaPatternAttribute : Attribute
{
    public SchemaPatternAttribute(string pattern) => Pattern = pattern;
    public string Pattern { get; }
}
