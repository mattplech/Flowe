// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using System.Net;
using Microsoft.Extensions.Configuration;

namespace Flowe.Api.Transport;

/// <summary>
/// The reverse proxies whose <c>X-Forwarded-For</c> and <c>X-Forwarded-Proto</c> headers Flowe
/// believes: IP addresses or networks, separated by commas (architecture: Security, ADR 0040).
/// Empty by default, so a forwarded header from anyone is ignored.
/// </summary>
public sealed class TrustedProxiesOptions : IValidatableObject
{
    public const string Setting = "FLOWE_TRUSTED_PROXIES";

    [ConfigurationKeyName(Setting)]
    public string? Value { get; init; }

    /// <summary>
    /// A single address is a network of one; host bits in a network are dropped, so 10.0.0.5/24
    /// means 10.0.0.0/24. An invalid entry is left out here and refused by <see cref="Validate"/>,
    /// which stops the app at startup.
    /// </summary>
    public IReadOnlyList<IPNetwork> Networks => field ??= [.. Entries(Value).Select(TryParse).OfType<IPNetwork>()];

    /// <summary>Whether the sender is a trusted proxy; an IPv4 address in its IPv6 form counts as itself.</summary>
    public bool Trusts(IPAddress address)
    {
        var plain = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        return Networks.Any(network => network.Contains(plain));
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var entry in Entries(Value).Where(entry => TryParse(entry) is null))
        {
            yield return new ValidationResult(Message(entry), [nameof(Value)]);
        }
    }

    private static string[] Entries(string? value) =>
        value?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];

    private static IPNetwork? TryParse(string entry)
    {
        if (entry.Contains('/', StringComparison.Ordinal))
        {
            return IPNetwork.TryParse(entry, out var network) ? network : null;
        }

        return IPAddress.TryParse(entry, out var address)
            ? new IPNetwork(address, address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 32 : 128)
            : null;
    }

    private static string Message(string entry) =>
        $"{Setting} must list IP addresses or networks separated by commas, such as 172.31.250.2 or 10.0.0.0/24; "
        + $"'{entry}' is neither.";
}
