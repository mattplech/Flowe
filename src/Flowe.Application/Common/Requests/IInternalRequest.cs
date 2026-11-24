// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Requests;

/// <summary>
/// Authorization kind: only the System actor may run it, and it runs nothing else. Background
/// jobs and the emergency command; no endpoint, hub method or tool may call it (ADR 0003, ADR 0004).
/// </summary>
public interface IInternalRequest;
