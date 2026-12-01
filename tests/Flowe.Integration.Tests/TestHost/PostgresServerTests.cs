// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Integration.Tests.TestHost;

public sealed class PostgresServerTests
{
    [Fact]
    public void The_database_image_is_pinned_to_a_digest()
    {
        // The tests read the image from the Compose file, so a floating tag there would let them run
        // on whatever the tag points to that day.
        PostgresServer.Image.ShouldMatch(@"^postgres:\d+\.\d+@sha256:[0-9a-f]{64}$");
    }
}
