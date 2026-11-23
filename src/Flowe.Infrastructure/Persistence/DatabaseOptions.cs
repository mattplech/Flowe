// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace Flowe.Infrastructure.Persistence;

/// <summary>
/// Where the database is, and how the owner role signs in to it (architecture: Deployment and
/// operations). Each property is read from the environment variable its key names.
/// </summary>
public sealed class DatabaseOptions
{
    /// <summary>
    /// The owner password that docker-compose.yml uses when none is set, so that Flowe runs without
    /// configuration on a developer's machine. It is public, so the app accepts it only while its
    /// public URL is a local address (ADR 0033).
    /// </summary>
    public const string DevelopmentPassword = "flowe-development-password";

    [ConfigurationKeyName("FLOWE_DB_HOST")]
    [Required]
    public string Host { get; init; } = "db";

    [ConfigurationKeyName("FLOWE_DB_PORT")]
    [Range(1, 65535)]
    public int Port { get; init; } = 5432;

    /// <summary>
    /// The runtime role is named after the database (ADR 0032), so the name is restricted to what
    /// keeps <c>&lt;name&gt;_app</c> a plain PostgreSQL identifier within its 63-character limit.
    /// </summary>
    [ConfigurationKeyName("FLOWE_DB_NAME")]
    [RegularExpression(
        "^[a-z][a-z0-9_]{0,58}$",
        ErrorMessage = "FLOWE_DB_NAME must be 1–59 lower-case letters, digits or underscores, starting with a letter.")]
    public string Name { get; init; } = "flowe";

    /// <summary>The owner role: used at startup for migrations and the runtime role, never for requests.</summary>
    [ConfigurationKeyName("FLOWE_DB_USER")]
    [Required]
    public string Owner { get; init; } = "flowe";

    [ConfigurationKeyName("FLOWE_DB_PASSWORD")]
    [Required(ErrorMessage = "Set FLOWE_DB_PASSWORD to the password of the database owner role.")]
    public string OwnerPassword { get; init; } = "";
}
