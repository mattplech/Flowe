// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;

namespace Flowe.Web.Hosting;

/// <summary>The address users open Flowe at (architecture: Deployment and operations, Configuration).</summary>
internal sealed class PublicUrlOptions : IValidatableObject
{
    [ConfigurationKeyName("FLOWE_PUBLIC_BASE_URL")]
    [Required(ErrorMessage = "Set FLOWE_PUBLIC_BASE_URL to the address users open Flowe at, e.g. https://flowe.example.com.")]
    public Uri? BaseUrl { get; init; }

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
