// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace Flowe.Api;

/// <summary>
/// The address users open Flowe at (architecture: Deployment and operations, Configuration). The
/// session cookie and the CSRF origin check are built from it, never from the request.
/// </summary>
public sealed class PublicUrlOptions : IValidatableObject
{
    [ConfigurationKeyName("FLOWE_PUBLIC_BASE_URL")]
    [Required(ErrorMessage = "Set FLOWE_PUBLIC_BASE_URL to the address users open Flowe at, e.g. https://flowe.example.com.")]
    public Uri? BaseUrl { get; init; }

    /// <summary>The origin browsers send in the <c>Origin</c> header, such as <c>https://flowe.example.com</c>.</summary>
    public string Origin => Required.GetLeftPart(UriPartial.Authority);

    public bool IsHttps => Required.Scheme == Uri.UriSchemeHttps;

    private Uri Required => BaseUrl ?? throw new InvalidOperationException("FLOWE_PUBLIC_BASE_URL isn't set.");

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BaseUrl is not null and not { IsAbsoluteUri: true, Scheme: "http" or "https" })
        {
            yield return new ValidationResult(
                "FLOWE_PUBLIC_BASE_URL must be an absolute http or https address, e.g. https://flowe.example.com.",
                [nameof(BaseUrl)]);
        }
    }
}
