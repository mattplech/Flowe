// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api;
using Flowe.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

namespace Flowe.Web.Hosting;

/// <summary>
/// The development password of the database owner is published in docker-compose.yml. It is
/// accepted only while the public URL is a loopback address, where nobody else can use the app;
/// anywhere else the app refuses to start (ADR 0033).
/// </summary>
internal static class DefaultPasswordCheck
{
    public static void Run(IServiceProvider services)
    {
        var database = services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        var publicUrl = services.GetRequiredService<IOptions<PublicUrlOptions>>().Value.BaseUrl;

        if (database.OwnerPassword == DatabaseOptions.DevelopmentPassword && publicUrl is not { IsLoopback: true })
        {
            throw new InvalidOperationException(
                $"FLOWE_DB_PASSWORD is still the development password from docker-compose.yml, which is "
                + $"accepted only while FLOWE_PUBLIC_BASE_URL is a local address, not {publicUrl}. "
                + "Set a password of your own (see .env.example and the README).");
        }
    }
}
