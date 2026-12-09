// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Requests;

/// <summary>
/// Authorization kind: the admin area. The actor needs the system permission the policy names
/// (requirements §6.7); otherwise the request is forbidden (ADR 0003).
/// </summary>
public interface ISystemRequest;
