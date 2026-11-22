# 0002. Use-case pipeline without a mediator library

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §5.2, §14.1 · architecture: [Application core](../architecture.md#4-application-core)

## Context

Every operation must be implemented once in the Application layer and called from REST, MCP and SignalR (§5.2). Cross-cutting concerns — authorization, validation, rate limiting, transactions, logging — must apply to every operation in the same way, without "god" services (§14.1).

The usual .NET answer is MediatR with pipeline behaviours. Since 2025, MediatR (like AutoMapper) is commercially licensed. A mediator also hides the call graph: "go to definition" on `Send(command)` leads nowhere useful, which hurts readability in a project whose first goal is code quality.

## Decision

- Each use case is a request record (`ICommand<TResult>` or `IQuery<TResult>`) with exactly one handler (`ICommandHandler<TCommand, TResult>` / `IQueryHandler<TQuery, TResult>`). Request, handler and validator sit in one feature folder.
- Adapters (endpoints, tools, hub methods) **inject the handler interface they call**. There is no dispatcher.
- Cross-cutting concerns are **decorators**, registered once with Scrutor in the composition root, in a fixed order: logging → rate limiting → authorization → validation → transaction → handler.
- Handlers return `Result<T>`. Expected failures are `Error` values with stable codes, not exceptions. Exceptions remain for bugs and infrastructure failures.
- Validation uses FluentValidation in the Application layer and reports every invalid field.
- Mapping between entities and DTOs is written by hand: small static `ToDto` methods or projections in read services.

## Alternatives considered

- **MediatR.** Familiar, but now commercially licensed, and it adds reflection-based dispatch that obscures the call graph.
- **martinothamar/Mediator** (MIT, source-generated). A good library, but it still adds indirection we don't need when every adapter knows exactly which use case it calls.
- **Exceptions for expected failures.** Hidden control flow, harder to map to MCP error results, and slower in rejection-heavy paths such as authorization.
- **AutoMapper or Mapperly.** AutoMapper is commercial; source-generated mapping adds little for DTOs that are mostly projections.

## Consequences

- "Go to definition" from an endpoint lands on the handler, so the code is easy to follow.
- The decorator order is defined in one place and covered by tests.
- Registration relies on assembly scanning. An architecture test checks that every request has exactly one handler, so a missing registration fails CI, not production.
- Each decorator must stay small and generic; anything specific to one use case belongs in its handler.
