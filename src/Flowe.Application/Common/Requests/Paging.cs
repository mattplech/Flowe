// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Requests;

/// <summary>
/// The page sizes of lists that grow without limit, which return <c>{ items, nextCursor }</c>
/// (requirements §11, architecture: Transport details).
/// </summary>
public static class Paging
{
    public const int DefaultLimit = 50;

    public const int MaxLimit = 200;

    public static int LimitOf(int? limit) => limit ?? DefaultLimit;
}
