# C# conventions

## Files and types

- One top-level type per file, file-scoped namespaces, namespace equals folder. Exception: the partial `Mapper` files.
- No nested types. Exception: the route groups in `ApiRoutes`. Do not copy the few older ones.
- No comments. Exception: `///` on CLI commands, because ConsoleAppFramework generates the help text from them.
- No tuples; name the data with a record.
- Every project has one root `Abstraction/` folder with its interfaces, grouped by feature. Interfaces declare instance members only, no `static abstract` or `static virtual`.
- Empty lists are `[]`, never `null`. Prefer collection expressions over `.ToList()`.

## Where logic belongs

- Logic that only reads a type's own data is a member of that type. Store records are the exception and stay plain data.
- Equality that always holds is `IEquatable<T>`, a natural order is `IComparable<T>`. A special rule is a `<Name>Comparer`.
- Static classes are for parsers, mappers, message builders, logic on types of another module and steps over several objects.
- A static class never reads ambient state such as environment variables, user folders, the current directory or the time. It takes the value as a parameter or becomes a service with `IUserEnvironment` or `TimeProvider`. Otherwise tests touch the real home folder.

## Shared building blocks

Use these from `Laneforge.Common` instead of writing your own:

| Need | Use |
|---|---|
| Start a process | `IProcessRunner`, never `Process.Start` |
| A process that must not outlive the host | `ProcessRequest.EndsWithHost`. `IOwnedProcesses` records it, and the next start ends what a crash left behind. It ends a process only when id and start time both match |
| Cache or single flight | `IRuntimeCaches` with an `ICacheKey<TValue>` type |
| Lock per key | `IRuntimeLocks` with an `ILockKey` type, never a dictionary of `SemaphoreSlim` |
| Wait for something later | `IRuntimeFactory` instead of your own `TaskCompletionSource` registry. `CodexAppServerClient` keeps one for its protocol |
| Laneforge folders | `ILaneforgeDirectories` |
| Compare paths or use one as a key | `IPathRules`, `PathKey` |
| Find an executable | `IExecutableLocator` |
| Environment and user folders | `IUserEnvironment` |
| Durable file | `AtomicFile`, or `ISettings<T>` for user settings |
| Pooled buffer | `IBufferPool`, never `ArrayPool<T>` |

One purpose is one key type. App keys live in `Runtime/CacheKeys` and `Runtime/LockKeys`, Git keys in `Runtime/` of the Git module. Never reuse a key for a second cache or lock.

## Dependency injection and options

- Register services with `[SingletonService]`, `[ScopedService]`, `[TransientService]` or `[RegisterImplementations]`. Register by hand in `Add<Module>()` only what attributes cannot express.
- Options hold fixed technical configuration under `Laneforge:<Module>:<Area>`. Bind them with `BindConfiguration`, validate them with an `IValidateOptions<T>` type and `ValidateOnStart()`. Use `[OptionsValidator]` when data annotations are enough.
- Values the user can change in the app are [settings](settings.md), never options.

## Errors and texts

- Exceptions derive from `LaneforgeException` with the closest `LaneforgeErrorKind`: `Invalid`, `NotFound`, `Conflict`, `Unavailable`, `Failed`. Modules never choose an HTTP status; Server maps the kind, and the CLI maps the status back.
- Codes have the form `Area.Name`. A module keeps its stable codes in `<Module>ErrorCodes`. Contracts `ErrorCodes` mirrors those a client can see and holds the codes of App.
- The message is an English fallback. Every variable part also goes into `Values`, so the client can build the text itself. One code with several causes carries a `reason` from an `[EnumText]` enum. `detail` contains only original text of another program, such as stderr.
- Text that is not an error is a `DisplayText` with code, fallback and values. Its codes are in `<Module>TextCodes`, mirrored in Contracts `TextCodes`.
- Every code needs a text in `locales/en/`. See [i18n](../desktop/i18n.md#backend-texts).
- The database stores codes, enum texts and user content, never text in a UI language. A missing title or model is `null`, never a placeholder.

## Validation

A validator implements `IValidator<TMessage>`: synchronous, adding to `ref ValidationErrors`. The pipeline collects all failures into one `Validation.Failed` error with one entry per field. Handlers assume valid input.

## Mapping

- All App mapping is in the static partial class `Mapper` in `Mappers/`, one file per target type, with overloads named `Map`. A second target from the same source gets a descriptive name.
- Mappers are synchronous and without dependencies. What needs a service or lookup is a view service in its area, such as `SessionViews`, that calls `Mapper.Map`.
- Enum conversions are generated: list the pair as `[EnumMap<TSource, TTarget>]` in `Mapper.Enums.cs`. Never write `Enum.Parse`, a `ToString()` conversion or a switch that maps enum members one to one.

## Generated code

Prefer these attributes over handwritten code. They are checked at build time and safe for Native AOT.

| Generator | Declared with | Diagnostics |
|---|---|---|
| Service registration | the service attributes above | `LFDI` |
| Enum mapping | `[EnumMap<,>]` | `LFEM` |
| Enum text | `[EnumText]` with `[Text]` on every member, lowercase kebab-case | `LFET` |
| Git commands | `[GitCommand]`, `[GhCommand]` | `LFGC` |
| Store mapping | `[StoreTable]` and the other store attributes | `LFSM` |

## Performance

- Hot paths use pooled buffers and spans, avoid LINQ and use `SearchValues`. Use `Memory<T>` across an `await` and `Span<T>` only in synchronous code. Limit `stackalloc` to 1 KB.
- Dispose every rented buffer and every line from `IRunningProcess.ReadLinesAsync`.
- Each module measures through one internal `<Module>Metrics` meter at central points.
- [Benchmarks](../benchmarks.md) say when a measurement is required.

## Native AOT

Server and CLI are published with Native AOT and must build without trim or AOT warnings. Use source-generated `System.Text.Json`, no reflection and no EF Core at runtime.

## Build

Warnings are errors. Package versions are central in `backend/Directory.Packages.props`, and `global.json` pins the SDK.
