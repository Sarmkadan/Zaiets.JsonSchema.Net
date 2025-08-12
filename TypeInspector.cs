// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Reflection;
using System.Text.Json.Serialization;

namespace Zaiets.JsonSchema.Net;

/// <summary>
/// Internal reflection utilities for mapping CLR types to JSON Schema concepts.
/// </summary>
internal static class TypeInspector
{
    private static readonly Dictionary<Type, (string SchemaType, string? Format)> s_primitiveMap =
        new()
        {
            [typeof(bool)] = (SchemaTypes.Boolean, null),
            [typeof(byte)] = (SchemaTypes.Integer, SchemaFormats.Int32),
            [typeof(sbyte)] = (SchemaTypes.Integer, SchemaFormats.Int32),
            [typeof(short)] = (SchemaTypes.Integer, SchemaFormats.Int32),
            [typeof(ushort)] = (SchemaTypes.Integer, SchemaFormats.Int32),
            [typeof(int)] = (SchemaTypes.Integer, SchemaFormats.Int32),
            [typeof(uint)] = (SchemaTypes.Integer, SchemaFormats.Int32),
            [typeof(long)] = (SchemaTypes.Integer, SchemaFormats.Int64),
            [typeof(ulong)] = (SchemaTypes.Integer, SchemaFormats.Int64),
            [typeof(float)] = (SchemaTypes.Number, SchemaFormats.Float),
            [typeof(double)] = (SchemaTypes.Number, SchemaFormats.Double),
            [typeof(decimal)] = (SchemaTypes.Number, SchemaFormats.Double),
            [typeof(string)] = (SchemaTypes.String, null),
            [typeof(char)] = (SchemaTypes.String, null),
            [typeof(Guid)] = (SchemaTypes.String, SchemaFormats.Uuid),
            [typeof(Uri)] = (SchemaTypes.String, SchemaFormats.Uri),
            [typeof(DateTime)] = (SchemaTypes.String, SchemaFormats.DateTime),
            [typeof(DateTimeOffset)] = (SchemaTypes.String, SchemaFormats.DateTime),
            [typeof(DateOnly)] = (SchemaTypes.String, SchemaFormats.Date),
            [typeof(TimeOnly)] = (SchemaTypes.String, SchemaFormats.Time),
            [typeof(TimeSpan)] = (SchemaTypes.String, SchemaFormats.Duration),
            [typeof(byte[])] = (SchemaTypes.String, SchemaFormats.Byte),
            [typeof(object)] = (SchemaTypes.Object, null),
        };

    public static bool TryGetPrimitive(Type type, out string schemaType, out string? format)
    {
        if (s_primitiveMap.TryGetValue(type, out var entry))
        {
            schemaType = entry.SchemaType;
            format = entry.Format;
            return true;
        }
        schemaType = default!;
        format = null;
        return false;
    }

    public static bool IsNullableValueType(Type type, out Type underlying)
    {
        var u = Nullable.GetUnderlyingType(type);
        underlying = u ?? type;
        return u is not null;
    }

    public static bool IsNullableReferenceType(PropertyInfo property)
    {
        var ctx = new NullabilityInfoContext();
        var info = ctx.Create(property);
        return info.WriteState is NullabilityState.Nullable
               || info.ReadState is NullabilityState.Nullable;
    }

    public static bool IsArrayLike(Type type)
    {
        if (type == typeof(string) || type == typeof(byte[])) return false;
        if (type.IsArray) return true;
        if (!type.IsGenericType) return false;

        return type.GetInterfaces()
            .Append(type)
            .Any(i => i.IsGenericType
                      && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
    }

    public static Type? GetArrayElementType(Type type)
    {
        if (type.IsArray) return type.GetElementType();

        var enumerableInterface = type.GetInterfaces()
            .Append(type)
            .FirstOrDefault(i => i.IsGenericType
                                 && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));

        return enumerableInterface?.GetGenericArguments()[0];
    }

    public static bool IsDictionaryLike(Type type, out Type? keyType, out Type? valueType)
    {
        var dictInterface = type.GetInterfaces()
            .Append(type)
            .FirstOrDefault(i => i.IsGenericType
                                 && (i.GetGenericTypeDefinition() == typeof(IDictionary<,>)
                                     || i.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>)));

        if (dictInterface is not null)
        {
            var args = dictInterface.GetGenericArguments();
            keyType = args[0];
            valueType = args[1];
            return true;
        }

        keyType = null;
        valueType = null;
        return false;
    }

    public static string ResolvePropertyName(PropertyInfo property)
    {
        var jsonAttr = property.GetCustomAttribute<JsonPropertyNameAttribute>();
        if (jsonAttr is not null) return jsonAttr.Name;

        var name = property.Name;
        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    public static IEnumerable<PropertyInfo> GetSerializableProperties(Type type)
        => type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
               .Where(p => p.CanRead
                   && p.GetCustomAttribute<SchemaIgnoreAttribute>() is null
                   && p.GetCustomAttribute<JsonIgnoreAttribute>() is null);
}
