# ADR 0006: Backend module architecture

- Status: Accepted
- Date: 2026-12-07

## Context

The original Core and Host projects combine agent integrations, Git, application state, persistence and transport concerns. Their broad reference surface makes ownership unclear and prevents compile-time enforcement of dependency direction. The Native AOT executables also need generated registration and source-generated serialization to remain trim-safe.

## Decision

Split the backend into Common, Git, Agents, App and Server modules while retaining Contracts and CLI. During migration, Core and Host remain operational until the final cutover.

The reference graph is:

- Git → Common.
- Agents → Common.
- App → Contracts, Agents, Git, Common.
- Server → App, Contracts, Common.
- CLI → App, Agents, Git, Common, Contracts.

Git and Agents never reference each other, App, Contracts or Server. Server never references Git or Agents. Every source project consumes Laneforge.SourceGenerators as an analyzer.

Each module exposes one registration interface, `Add<Module>()`. It calls the generated internal `AddLaneforge<Module>Services()` and registers only configuration that attributes cannot express. Modules never call another module's registration; Server and CLI are the composition roots.

Public module interfaces live in the root `Abstraction/` folder. Models and exceptions are the other permitted public types. Implementations stay internal, with internals visible only to the module's own tests. App also exposes internals to Migrations and Benchmarks; Git and Agents expose internals to Benchmarks.

App owns use-case composition and the persistence unit of work. Server is a thin HTTP/SSE adapter. Contracts contains transport records and mirrored values, not domain behavior. Shared test adapters and fixtures live in Laneforge.Testing. Module-specific tests exercise public registration and behavior interfaces. No architecture-test project is added; project references enforce the graph.

## Consequences

- Invalid dependency directions fail at compile time.
- Agent and Git implementations remain reusable outside the host.
- Composition is explicit and Native AOT-safe.
- The migration temporarily carries both the new skeleton and legacy Core/Host projects.
- Public interfaces require deliberate placement and module-owned tests.
