// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Security;

namespace Flowe.Application.Tests.Fakes;

/// <summary>Predictable secrets, so tests can tell which secret went where.</summary>
internal sealed class FakeSecrets : ISecretGenerator
{
    public const string SetupCode = "K7QD-M2XW-9FHR";

    private int _tokens;

    public string CreateToken() => $"token-{++_tokens}";

    public string CreateSetupCode() => SetupCode;

    public string Hash(string secret) => $"hash({secret})";
}
