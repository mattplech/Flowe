// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;

namespace Flowe.Web.Hosting;

/// <summary>Architecture: Deployment and operations, Source code link (AGPL).</summary>
internal sealed class SourceCodeOptions : IValidatableObject
{
    /// <summary>
    /// Installations that modify Flowe must point the link to their own source code. Empty, as
    /// Compose passes it when it isn't set, means the public repository.
    /// </summary>
    [ConfigurationKeyName("FLOWE_SOURCE_URL")]
    public string? Url { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Url))
        {
            yield break;
        }

        if (!Uri.TryCreate(Url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
        {
            yield return new ValidationResult(
                "FLOWE_SOURCE_URL must be an absolute http or https address, e.g. https://git.example.com/flowe.",
                [nameof(Url)]);
        }
    }
}
