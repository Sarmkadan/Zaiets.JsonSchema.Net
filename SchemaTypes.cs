// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

namespace Zaiets.JsonSchema.Net;

/// <summary>
/// Well-known JSON Schema type names.
/// </summary>
public static class SchemaTypes
{
    public const string String = "string";
    public const string Number = "number";
    public const string Integer = "integer";
    public const string Boolean = "boolean";
    public const string Array = "array";
    public const string Object = "object";
    public const string Null = "null";
}

/// <summary>
/// Well-known JSON Schema string format values.
/// </summary>
public static class SchemaFormats
{
    public const string DateTime = "date-time";
    public const string Date = "date";
    public const string Time = "time";
    public const string Duration = "duration";
    public const string Email = "email";
    public const string IdnEmail = "idn-email";
    public const string Hostname = "hostname";
    public const string Ipv4 = "ipv4";
    public const string Ipv6 = "ipv6";
    public const string Uri = "uri";
    public const string UriReference = "uri-reference";
    public const string Uuid = "uuid";
    public const string Password = "password";
    public const string Byte = "byte";
    public const string Binary = "binary";
    public const string Int32 = "int32";
    public const string Int64 = "int64";
    public const string Float = "float";
    public const string Double = "double";
    public const string Phone = "phone";
}

/// <summary>
/// Supported JSON Schema specification versions.
/// </summary>
public enum JsonSchemaVersion
{
    /// <summary>JSON Schema Draft 7 (http://json-schema.org/draft-07/schema#)</summary>
    Draft7,
    /// <summary>JSON Schema Draft 2020-12 (https://json-schema.org/draft/2020-12/schema)</summary>
    Draft202012,
}

public static class JsonSchemaVersionExtensions
{
    public static string ToSchemaUri(this JsonSchemaVersion version) => version switch
    {
        JsonSchemaVersion.Draft7 => "http://json-schema.org/draft-07/schema#",
        JsonSchemaVersion.Draft202012 => "https://json-schema.org/draft/2020-12/schema",
        _ => throw new ArgumentOutOfRangeException(nameof(version), version, null),
    };
}
