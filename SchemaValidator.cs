// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Zaiets.JsonSchema.Net;

/// <summary>
/// Validates JSON instances against a <see cref="JsonSchemaDocument"/>.
/// Supports: type, required, properties, minLength, maxLength, pattern,
/// minimum, maximum, minItems, maxItems, uniqueItems, enum, anyOf, allOf, oneOf.
/// </summary>
public static class SchemaValidator
{
    /// <summary>Validates a JSON string against the schema.</summary>
    public static SchemaValidationResult Validate(string json, JsonSchemaDocument schema)
    {
        JsonElement element;
        try
        {
            element = JsonDocument.Parse(json).RootElement;
        }
        catch (JsonException ex)
        {
            return SchemaValidationResult.Failure(new ValidationError
            {
                Path = "/",
                Message = $"Invalid JSON: {ex.Message}",
                SchemaKeyword = "parse",
            });
        }
        return Validate(element, schema, "/");
    }

    /// <summary>Validates a deserialized object against the schema.</summary>
    public static SchemaValidationResult Validate<T>(T instance, JsonSchemaDocument schema)
    {
        var json = JsonSerializer.Serialize(instance);
        return Validate(json, schema);
    }

    /// <summary>Validates a <see cref="JsonElement"/> against the schema.</summary>
    public static SchemaValidationResult Validate(JsonElement element, JsonSchemaDocument schema)
        => Validate(element, schema, "/");

    private static SchemaValidationResult Validate(JsonElement element, JsonSchemaDocument schema, string path)
    {
        var errors = new List<ValidationError>();

        // ── $ref (basic, non-recursive) ─────────────────────────────────────
        if (schema.Ref is not null)
            return SchemaValidationResult.Success; // $ref resolution requires the root schema context

        // ── type ────────────────────────────────────────────────────────────
        if (schema.Type is not null)
        {
            var allowedTypes = schema.Type is JsonArray arr
                ? arr.Select(n => n?.GetValue<string>() ?? "").ToArray()
                : new[] { schema.Type.GetValue<string>() };

            if (!allowedTypes.Any(t => MatchesType(element, t)))
                errors.Add(new ValidationError
                {
                    Path = path,
                    Message = $"Expected type [{string.Join(", ", allowedTypes)}], got {element.ValueKind}",
                    SchemaKeyword = "type",
                });
        }

        // ── enum ────────────────────────────────────────────────────────────
        if (schema.Enum is { } enumValues && enumValues.Count > 0)
        {
            var raw = element.GetRawText();
            if (!enumValues.Any(ev => ev?.ToJsonString() == raw))
                errors.Add(new ValidationError
                {
                    Path = path,
                    Message = $"Value must be one of the allowed enum values.",
                    SchemaKeyword = "enum",
                });
        }

        // ── const ───────────────────────────────────────────────────────────
        if (schema.Const is not null && element.GetRawText() != schema.Const.ToJsonString())
            errors.Add(new ValidationError { Path = path, Message = "Value must equal const.", SchemaKeyword = "const" });

        // ── String validations ───────────────────────────────────────────────
        if (element.ValueKind == JsonValueKind.String)
        {
            var str = element.GetString() ?? "";

            if (schema.MinLength is { } minLen && str.Length < minLen)
                errors.Add(Error(path, "minLength", $"String length {str.Length} is less than minLength {minLen}."));

            if (schema.MaxLength is { } maxLen && str.Length > maxLen)
                errors.Add(Error(path, "maxLength", $"String length {str.Length} exceeds maxLength {maxLen}."));

            if (schema.Pattern is { } pattern && !Regex.IsMatch(str, pattern))
                errors.Add(Error(path, "pattern", $"String does not match pattern '{pattern}'."));
        }

        // ── Numeric validations ──────────────────────────────────────────────
        if (element.ValueKind == JsonValueKind.Number && element.TryGetDouble(out var num))
        {
            if (schema.Minimum is { } min && num < min)
                errors.Add(Error(path, "minimum", $"Value {num} is less than minimum {min}."));

            if (schema.Maximum is { } max && num > max)
                errors.Add(Error(path, "maximum", $"Value {num} exceeds maximum {max}."));

            if (schema.MultipleOf is { } mult && mult != 0 && num % mult != 0)
                errors.Add(Error(path, "multipleOf", $"Value {num} is not a multiple of {mult}."));

            if (schema.ExclusiveMinimum is JsonValue exMin
                && exMin.TryGetValue<double>(out var exMinVal) && num <= exMinVal)
                errors.Add(Error(path, "exclusiveMinimum", $"Value {num} must be greater than {exMinVal}."));

            if (schema.ExclusiveMaximum is JsonValue exMax
                && exMax.TryGetValue<double>(out var exMaxVal) && num >= exMaxVal)
                errors.Add(Error(path, "exclusiveMaximum", $"Value {num} must be less than {exMaxVal}."));
        }

        // ── Object validations ───────────────────────────────────────────────
        if (element.ValueKind == JsonValueKind.Object)
        {
            // required
            if (schema.Required is { } required)
            {
                foreach (var req in required)
                    if (!element.TryGetProperty(req, out _))
                        errors.Add(Error(path, "required", $"Required property '{req}' is missing."));
            }

            // properties
            if (schema.Properties is { } props)
            {
                foreach (var (propName, propSchema) in props)
                {
                    if (element.TryGetProperty(propName, out var propElement))
                    {
                        var propResult = Validate(propElement, propSchema, $"{path}/{propName}");
                        errors.AddRange(propResult.Errors);
                    }
                }
            }

            // minProperties / maxProperties
            var propCount = element.EnumerateObject().Count();
            if (schema.MinProperties is { } minP && propCount < minP)
                errors.Add(Error(path, "minProperties", $"Object has {propCount} properties, minimum is {minP}."));
            if (schema.MaxProperties is { } maxP && propCount > maxP)
                errors.Add(Error(path, "maxProperties", $"Object has {propCount} properties, maximum is {maxP}."));
        }

        // ── Array validations ────────────────────────────────────────────────
        if (element.ValueKind == JsonValueKind.Array)
        {
            var items = element.EnumerateArray().ToArray();

            if (schema.MinItems is { } minI && items.Length < minI)
                errors.Add(Error(path, "minItems", $"Array has {items.Length} items, minimum is {minI}."));

            if (schema.MaxItems is { } maxI && items.Length > maxI)
                errors.Add(Error(path, "maxItems", $"Array has {items.Length} items, maximum is {maxI}."));

            if (schema.UniqueItems == true)
            {
                var rawItems = items.Select(i => i.GetRawText()).ToList();
                if (rawItems.Count != rawItems.Distinct().Count())
                    errors.Add(Error(path, "uniqueItems", "Array items must be unique."));
            }

            if (schema.Items is { } itemSchema)
            {
                for (var i = 0; i < items.Length; i++)
                {
                    var itemResult = Validate(items[i], itemSchema, $"{path}/{i}");
                    errors.AddRange(itemResult.Errors);
                }
            }
        }

        // ── Composition ──────────────────────────────────────────────────────
        if (schema.AllOf is { } allOf)
        {
            foreach (var sub in allOf)
            {
                var r = Validate(element, sub, path);
                errors.AddRange(r.Errors);
            }
        }

        if (schema.AnyOf is { } anyOf)
        {
            if (!anyOf.Any(sub => Validate(element, sub, path).IsValid))
                errors.Add(Error(path, "anyOf", "Value does not match any of the anyOf schemas."));
        }

        if (schema.OneOf is { } oneOf)
        {
            var matchCount = oneOf.Count(sub => Validate(element, sub, path).IsValid);
            if (matchCount != 1)
                errors.Add(Error(path, "oneOf", $"Value must match exactly one oneOf schema (matched {matchCount})."));
        }

        if (schema.Not is { } not && Validate(element, not, path).IsValid)
            errors.Add(Error(path, "not", "Value must not match the 'not' schema."));

        return errors.Count == 0
            ? SchemaValidationResult.Success
            : new SchemaValidationResult(false, errors);
    }

    private static bool MatchesType(JsonElement element, string schemaType) => schemaType switch
    {
        SchemaTypes.String => element.ValueKind == JsonValueKind.String,
        SchemaTypes.Number => element.ValueKind == JsonValueKind.Number,
        SchemaTypes.Integer => element.ValueKind == JsonValueKind.Number
                               && element.TryGetInt64(out _),
        SchemaTypes.Boolean => element.ValueKind is JsonValueKind.True or JsonValueKind.False,
        SchemaTypes.Array => element.ValueKind == JsonValueKind.Array,
        SchemaTypes.Object => element.ValueKind == JsonValueKind.Object,
        SchemaTypes.Null => element.ValueKind == JsonValueKind.Null,
        _ => true,
    };

    private static ValidationError Error(string path, string keyword, string message)
        => new() { Path = path, SchemaKeyword = keyword, Message = message };
}

/// <summary>
/// The result of validating a JSON instance against a schema.
/// </summary>
public sealed class SchemaValidationResult
{
    public static readonly SchemaValidationResult Success = new(true, []);

    public bool IsValid { get; }
    public IReadOnlyList<ValidationError> Errors { get; }

    internal SchemaValidationResult(bool isValid, IReadOnlyList<ValidationError> errors)
    {
        IsValid = isValid;
        Errors = errors;
    }

    public static SchemaValidationResult Failure(params ValidationError[] errors)
        => new(false, errors);

    public override string ToString()
        => IsValid ? "Valid" : $"Invalid: {string.Join("; ", Errors)}";
}

/// <summary>
/// Describes a single schema validation failure.
/// </summary>
public sealed class ValidationError
{
    /// <summary>JSON Pointer to the failing location in the instance (e.g. <c>/address/city</c>).</summary>
    public required string Path { get; init; }

    /// <summary>Human-readable description of the failure.</summary>
    public required string Message { get; init; }

    /// <summary>The JSON Schema keyword that triggered this error.</summary>
    public string? SchemaKeyword { get; init; }

    public override string ToString() => $"[{SchemaKeyword ?? "?"}] {Path}: {Message}";
}
