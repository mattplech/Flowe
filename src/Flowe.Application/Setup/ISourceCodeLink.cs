// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Setup;

/// <summary>
/// Where the source code of the running version is: the AGPL requires offering it to everyone who
/// uses Flowe over the network (requirements §13.2, architecture: Source code link).
/// </summary>
public interface ISourceCodeLink
{
    Uri Url { get; }
}
