# 0028. Licensing and dependency policy

- **Status:** Accepted (the license on 2026-11-21, the dependency policy on 2026-11-22)
- **Date:** 2026-11-20
- **Revised:** 2026-12-09 (step 4: ImageSharp is replaced by SkiaSharp (MIT), because its later versions need a license key to build; see [ADR 0045](0045-images-processed-with-skiasharp.md))
- **Related:** requirements §1.1, §4.1, §13.2, §14.3 · architecture: [Libraries](../architecture.md#24-libraries), [Deployment and operations](../architecture.md#28-deployment-and-operations)

## Context

The repository is public, and Flowe is meant to stay free software under a GNU license. The family has two candidates for an application:

- **GPL-3.0:** whoever *distributes* the software must offer its source. Running a modified Flowe as a service for others isn't distribution, so the changes could stay private.
- **AGPL-3.0:** whoever lets people *use the software over a network* must also offer them the source of the version they run (section 13).

Flowe is a self-hosted web application; a modified version is far more likely to be hosted than distributed.

Separately, several common .NET libraries switched to commercial licenses in 2025, and every dependency must be license-compatible and kept free of known vulnerabilities (§14.3).

## Decision

**License: AGPL-3.0-or-later.** It ensures that improvements to hosted copies of Flowe stay open. It is implemented as follows:

- the official license text in `LICENSE` at the repository root;
- a **Source code** link in the user menu and in the footer of every page reachable without signing in — sign-in, registration, setup and password reset (§13.2):
  - by default it points to the public repository at the exact commit the image was built from;
  - operators who modify Flowe must point it to their own source with `FLOWE_SOURCE_URL`;
- an SPDX line at the top of every source file: `SPDX-License-Identifier: AGPL-3.0-or-later`;
- the README states the license and what it means for people who modify and host Flowe.

**Dependencies:**

- **Allowed licenses:** only licenses compatible with AGPL-3.0 in shipped code — MIT, BSD, Apache-2.0, ISC, MPL-2.0, LGPL/GPL/AGPL-3.0 — and fonts under the SIL Open Font License.
- **ImageSharp** uses the "Six Labors Split License", which grants Apache-2.0 terms to open-source projects. Acceptable; noted in the README.
- **Excluded:** commercially licensed packages (MediatR 13+, AutoMapper 15+, FluentAssertions 8+, Duende IdentityServer).
- **Supply chain:**
  - exact version pins and lock files (NuGet central package management, `package-lock.json`);
  - Dependabot weekly;
  - the build fails on packages with known vulnerabilities; `npm audit` and CodeQL run in CI.
- **New dependencies** need a reason in the architecture document's library tables, and an ADR when significant.

## Alternatives considered

- **GPL-3.0-or-later.** Simpler obligations, but hosted modifications could stay closed.
- **LGPL-3.0.** Intended for libraries, not applications.
- **Permissive licenses (MIT, Apache-2.0).** They allow closed, modified versions to be shipped or hosted, which a GNU license is meant to prevent.

## Consequences

- Anyone who modifies Flowe and lets others use it must publish their changes. This is the intended effect.
- Some companies avoid AGPL software entirely. That is an accepted cost of strong copyleft.
- Contributors keep the copyright of their contributions under the same license; no contributor agreement is planned.
- License compatibility is checked whenever a dependency is added.
