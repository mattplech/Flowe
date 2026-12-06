// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Serialization;
using Flowe.Application.Common.Contracts;

namespace Flowe.Api.Http;

/// <summary>
/// Reads the fields of partial updates (architecture: REST API, Partial updates): a field that is
/// present, even as <c>null</c>, has a value; a missing field keeps the default, which has none.
/// The value itself is read with the other converters, so timestamps use the user's time zone.
/// </summary>
internal sealed class PatchValueJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(PatchValue<>);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(PatchValueConverter<>).MakeGenericType(typeToConvert.GetGenericArguments()[0]))!;

    private sealed class PatchValueConverter<T> : JsonConverter<PatchValue<T>>
    {
        /// <summary>A <c>null</c> in the body is a value too: it clears the field.</summary>
        public override bool HandleNull => true;

        public override PatchValue<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            new(JsonSerializer.Deserialize<T>(ref reader, options)!);

        public override void Write(Utf8JsonWriter writer, PatchValue<T> value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value.Value, options);
    }
}
