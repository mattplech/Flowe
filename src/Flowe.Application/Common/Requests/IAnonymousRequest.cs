// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Requests;

/// <summary>
/// Authorization kind: needs no actor. System status, setup and the sign-in steps; the HTTP layer
/// limits them per IP address instead (ADR 0003, ADR 0018).
/// </summary>
public interface IAnonymousRequest;
