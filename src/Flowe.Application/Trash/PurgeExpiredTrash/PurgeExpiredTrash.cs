// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Trash.PurgeExpiredTrash;

/// <summary>
/// The hourly trash purge (architecture: Background jobs): deletes every task, column and tag that
/// went to the trash more than 30 days ago permanently, in every project, a column with every task
/// in it (requirements §8.8). Safe to run twice.
/// </summary>
public sealed record PurgeExpiredTrash : ICommand<TrashPurge>, IInternalRequest;
