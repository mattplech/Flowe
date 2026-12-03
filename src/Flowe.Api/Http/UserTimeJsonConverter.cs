// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Time;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Flowe.Api.Http;

/// <summary>
/// Writes timestamps in the user's time zone, with its offset, and reads a timestamp without an
/// offset in that zone (requirements §14.4, ADR 0021). Requests without a user use UTC.
/// </summary>
internal sealed class UserTimeJsonConverter(IHttpContextAccessor httpContextAccessor) : JsonConverter<DateTimeOffset>
{
    private const string Utc = "UTC";

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.GetString() ?? throw new JsonException("A timestamp is a string.");
        if (!DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
        {
            throw new JsonException($"{text} isn't an ISO 8601 timestamp.");
        }

        return parsed.Kind == DateTimeKind.Unspecified
            ? UserTime.FromLocal(parsed, TimeZoneOfRequest())
            : DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(UserTime.ToZone(value, TimeZoneOfRequest()));

    private string TimeZoneOfRequest() =>
        httpContextAccessor.HttpContext?.RequestServices.GetService<IActorContext>()?.Actor?.TimeZoneId ?? Utc;
}
