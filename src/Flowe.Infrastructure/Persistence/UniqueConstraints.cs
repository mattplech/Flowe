// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Frozen;
using Flowe.Application.Common.Results;

namespace Flowe.Infrastructure.Persistence;

/// <summary>
/// The unique constraints that are the final arbiter for a value a use case checks first, with the
/// error that check gives. Losing a race therefore looks exactly like the friendly check (architecture:
/// Persistence). A violation of any other constraint is a bug and fails the request.
/// </summary>
internal static class UniqueConstraints
{
    private static readonly FrozenDictionary<string, string> ErrorCodes = new Dictionary<string, string>
    {
        ["pk_project_keys"] = Errors.ProjectKeyUnavailable.Code,
        ["ix_projects_key"] = Errors.ProjectKeyUnavailable.Code,
        ["ix_columns_project_id_name_key"] = Errors.ColumnNameTaken.Code,
        ["ix_tags_project_id_name_key"] = Errors.TagNameTaken.Code,
        ["ix_project_tags_project_id_name_key"] = Errors.ProjectTagNameTaken.Code,
        ["pk_username_claims"] = Errors.UsernameTaken.Code,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public static string? ErrorCodeOf(string constraintName) => ErrorCodes.GetValueOrDefault(constraintName);
}
