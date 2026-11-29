// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Setup;

/// <summary>
/// Where the source code of the running version is: the AGPL requires offering it to everyone who
/// uses Flowe over the network (requirements §13.2, architecture: Source code link). The footer's
/// "What's new" and "Documentation" links point into the same source, so an installation that
/// links its own source links its own changelog and documentation too.
/// </summary>
public interface ISourceCodeLink
{
    Uri Url { get; }

    /// <summary>The running version, e.g. "0.1.0", without the commit.</summary>
    string Version { get; }

    /// <summary><c>CHANGELOG.md</c> in the linked source.</summary>
    Uri ChangelogUrl => new($"{Url.AbsoluteUri.TrimEnd('/')}/CHANGELOG.md");

    /// <summary>The <c>docs</c> folder in the linked source.</summary>
    Uri DocumentationUrl => new($"{Url.AbsoluteUri.TrimEnd('/')}/docs");
}
