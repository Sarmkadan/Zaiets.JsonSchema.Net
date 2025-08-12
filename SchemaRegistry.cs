// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace Zaiets.JsonSchema.Net;

/// <summary>
/// Thread-safe cache of generated <see cref="JsonSchemaDocument"/> instances keyed by CLR type.
/// Avoids regenerating the same schema multiple times in long-lived processes.
/// </summary>
public sealed class SchemaRegistry
{
    private readonly ConcurrentDictionary<Type, JsonSchemaDocument> _cache = new();

    /// <summary>Registers a schema for the given type. Silently skips if already registered.</summary>
    public void Register(Type type, JsonSchemaDocument schema)
        => _cache.TryAdd(type, schema);

    /// <summary>Registers a schema for <typeparamref name="T"/>.</summary>
    public void Register<T>(JsonSchemaDocument schema)
        => Register(typeof(T), schema);

    /// <summary>Returns the cached schema for the given type, or <c>null</c> if not found.</summary>
    public JsonSchemaDocument? Get(Type type)
        => _cache.TryGetValue(type, out var schema) ? schema : null;

    /// <summary>Returns the cached schema for <typeparamref name="T"/>, or <c>null</c>.</summary>
    public JsonSchemaDocument? Get<T>() => Get(typeof(T));

    /// <summary>Attempts to retrieve the cached schema.</summary>
    public bool TryGet(Type type, [NotNullWhen(true)] out JsonSchemaDocument? schema)
        => _cache.TryGetValue(type, out schema);

    /// <summary>Returns <c>true</c> if a schema is already registered for the given type.</summary>
    public bool Contains(Type type) => _cache.ContainsKey(type);

    /// <summary>Returns <c>true</c> if a schema is already registered for <typeparamref name="T"/>.</summary>
    public bool Contains<T>() => Contains(typeof(T));

    /// <summary>
    /// Returns the cached schema if found; otherwise generates, caches, and returns a new one.
    /// </summary>
    public JsonSchemaDocument GetOrGenerate(Type type, Func<Type, JsonSchemaDocument> factory)
        => _cache.GetOrAdd(type, factory);

    /// <summary>Removes the cached schema for the given type.</summary>
    public bool Remove(Type type) => _cache.TryRemove(type, out _);

    /// <summary>Clears all cached schemas.</summary>
    public void Clear() => _cache.Clear();

    /// <summary>Number of cached schemas.</summary>
    public int Count => _cache.Count;

    /// <summary>Read-only view of all cached schemas.</summary>
    public IReadOnlyDictionary<Type, JsonSchemaDocument> All => _cache;
}
