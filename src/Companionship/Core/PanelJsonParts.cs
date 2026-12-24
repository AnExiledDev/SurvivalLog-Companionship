using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Companionship.Core;

/// <summary>
/// The JSON of the panel's bigger parts, kept from the last time. PanelData hands out the same objects until it reads
/// storage again, and never changes one it has handed out, so a part is only written again when it is a new object.
/// </summary>
public sealed class PanelJsonParts
{
    private readonly Dictionary<string, (object Source, byte[] Json)> _parts = new(StringComparer.Ordinal);

    internal void Write<T>(Utf8JsonWriter json, string name, T source, Action<Utf8JsonWriter, T> write)
        where T : class
    {
        if (!_parts.TryGetValue(name, out var part) || !ReferenceEquals(part.Source, source))
        {
            part = (source, PanelJson.Bytes(writer => write(writer, source)));
            _parts[name] = part;
        }

        json.WritePropertyName(name);
        json.WriteRawValue(part.Json, skipInputValidation: true);
    }
}
