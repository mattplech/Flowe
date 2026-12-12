// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Trash;

/// <summary>
/// The column or tag in the trash whose name a change asked for, carried as the <c>current</c> of
/// <c>column.name_in_trash</c> and <c>tag.name_in_trash</c>, so the client can offer to restore it
/// (requirements §8.2, §8.6).
/// </summary>
/// <param name="Id">The item's internal ID.</param>
/// <param name="Name">Its name.</param>
public sealed record ItemInTrash(Guid Id, string Name);
