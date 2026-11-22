# 0001. Clean Architecture solution structure

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §5.1, §5.2 · architecture: [Solution structure](../architecture.md#2-solution-structure), [Layer responsibilities](../architecture.md#3-layer-responsibilities)

## Context

The requirements prescribe Clean Architecture with four layers — Domain, Application, Infrastructure, Presentation — and requires automated tests for the dependency rules (§5.1).

Two rules pull in different directions:

- **The composition root must reference everything.** Something has to decide that `IFileStorage` means the volume-backed storage and `ITaskRepository` means the EF Core repository. §5.1 makes the web host that place and explicitly allows it to reference every layer.
- **Request-handling code may use only the Application layer.** Endpoints, hubs and tools are presentation code (§5.1, §5.2).

The layout suggested in §5.1 puts endpoints and hubs *inside* the host. They would then sit in a project that references Infrastructure, and only a namespace-based test would stop an endpoint from using the database directly. A stray `using` would compile.

## Decision

- **Six production projects:**

  | Project | References |
  |---|---|
  | `Flowe.Domain` | nothing |
  | `Flowe.Application` | Domain |
  | `Flowe.Infrastructure` | Application, Domain |
  | `Flowe.Api` — REST endpoints, SignalR hubs, authentication handlers, OAuth endpoints | Application; OpenIddict's ASP.NET Core integration |
  | `Flowe.Mcp` — MCP tools | Application |
  | `Flowe.Web` — host and composition root | everything |
- **`Flowe.Web` contains wiring only:** `Program.cs`, configuration binding, DI registration, middleware order, static files, and the entry point for CLI subcommands (whose thin handlers call Application use cases). It handles no requests.
- **`Flowe.Api` and `Flowe.Mcp` set `DisableTransitiveProjectReferences`.** Domain, which Application references, is therefore not visible to them at compile time. Application's public contracts (requests, DTOs and reference types such as `TaskRef`) use only primitives and Application types. Authorization policies, which name Domain permissions, sit on the handlers, which are internal to Application (ADR 0003).
- **Architecture tests (ArchUnitNET)** cover what references can't express:
  - forbidden packages per layer (no EF Core, ASP.NET Core, SignalR, Identity or MCP SDK in Application or Domain);
  - CLI code in `Flowe.Web` uses only Application;
  - the request conventions of ADR 0002 and ADR 0003.
- **Code is grouped by feature** inside every project (`Tasks/MoveTask/…`), not by technical type (`Handlers/`, `Validators/`).
- **The task entity's C# type is `TaskItem`**, because `Task` would clash with `System.Threading.Tasks.Task` in almost every async method. Everywhere else — tables, API, events, UI — it is "task".

## Alternatives considered

- **Endpoints and hubs inside `Flowe.Web`, as suggested.** One project fewer, but the central rule would rest on namespace conventions instead of the compiler.
- **A host that doesn't reference Infrastructure,** loading it at runtime through reflection or a "module" mechanism. This hides the wiring behind magic and makes startup harder to follow; referencing everything from the composition root is the standard, intended design.
- **A separate composition project** that references everything and exposes one `AddFlowe()` method. It only moves the "references everything" role to another project, adding a project without adding protection.
- **One project per feature (vertical-slice architecture).** It fits the delivery style, but conflicts with the mandated layers and makes rules that span features awkward.
- **One presentation project for REST and MCP.** Separate projects keep the MCP SDK out of the REST adapter and make each adapter's dependencies obvious.

## Consequences

- The compiler enforces that request-handling code can't reach Infrastructure or Domain. Architecture tests catch the rest.
- A new entry point (another protocol, a CLI) is a new adapter; the core doesn't change.
- Application needs its own small reference and DTO types instead of exposing Domain value objects. This is a little more code, in exchange for a clean contract.
- The live-update publisher, which needs SignalR's `IHubContext`, is implemented in `Flowe.Api` as an implementation of an Application port.
