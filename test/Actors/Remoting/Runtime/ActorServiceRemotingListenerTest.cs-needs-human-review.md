### 📝 Coverage gap — Provider lookup through actor types is not exercised

The SUT's distinctive behavior is the type-aware provider lookup at
[src/Actors/Remoting/Runtime/ActorServiceRemotingListener.cs](src/Actors/Remoting/Runtime/ActorServiceRemotingListener.cs#L19-L24):

```csharp
var types = new List<Type> { actorService.ActorTypeInformation.ImplementationType };
types.AddRange(actorService.ActorTypeInformation.InterfaceTypes);
var provider = ActorRemotingProviderAttribute.GetProvider(types);
```

The existing test in
[test/Actors/Remoting/Runtime/ActorServiceRemotingListenerTest.cs](test/Actors/Remoting/Runtime/ActorServiceRemotingListenerTest.cs#L30-L35)
installs the mocked provider via the static `entryAssembly` fallback in
[src/Actors/Remoting/ActorRemotingProviderAttribute.cs](src/Actors/Remoting/ActorRemotingProviderAttribute.cs#L88-L111).
Because `GetProvider` falls back to `entryAssembly` when no type-assembly provider is found, the test would still pass
if the SUT regressed to `GetProvider(null)` or `GetProvider()`. The `types` list passed to `GetProvider` is not
observed by the test.

**Why a clean test-only fix is impractical:**

`ActorRemotingProviderAttribute.GetProvider` discovers the per-type provider by calling
`t.GetTypeInfo().Assembly.GetCustomAttribute<ActorRemotingProviderAttribute>()` on each type. To force discovery
through one of the actor types' assemblies (rather than the `entryAssembly` fallback), one of these approaches is
needed, and each has a blocker:

1. **Apply `[assembly: ActorRemotingProvider(...)]` to the test assembly.** This is a process-wide singleton lookup
   and would bleed into every other test in `Microsoft.ServiceFabric.Actors.Tests` that asserts on the absence or
   default of the actor remoting provider (e.g. `ActorRemotingProviderAttributeTest`). The instructions forbid
   shared mutable state across tests.
2. **Emit a dynamic assembly with `Reflection.Emit`, attach the assembly attribute, and define an `Actor` subtype
   inside it.** `ActorService` requires an `ActorTypeInformation` instance, which is produced by the sealed factory
   `ActorTypeInformation.Get(Type)` with strict validation of the actor type's shape, generic context, and
   referenced interfaces. Reproducing that in a `Reflection.Emit` assembly is far more code than the SUT and would
   become its own fixture to maintain.
3. **Add an injection seam to the SUT** (e.g. an internal `Func<IEnumerable<Type>, ActorRemotingProviderAttribute>`
   hook). Cross-checked by opus as the only clean route, but explicitly called out as out of scope for a coverage
   fix in this PR.

The behavior of `GetProvider(types)` itself — including type-assembly lookup taking precedence over the
`entryAssembly` fallback — is exercised directly in
[test/Actors/Remoting/ActorRemotingProviderAttributeTest.cs](test/Actors/Remoting/ActorRemotingProviderAttributeTest.cs).
The remaining gap is verifying that `ActorServiceRemotingListener` passes the actor types into `GetProvider` rather
than calling the parameterless overload.

A human reviewer should decide whether to (a) accept the gap and rely on the `GetProvider` tests, or (b) introduce
an internal seam in `ActorServiceRemotingListener` so the type list can be observed.

### ❓ C# visibility — Redundant `public` on nested `LocalActor` constructor

Reported by **opus** (⚠️); cross-checked **Agree** by **gemini** (compiled and ran the test successfully with `public` removed; verified `ActorTypeInformation.Get` does not reflect over constructor visibility); cross-checked **Disagree** by **gpt** (actor activation via `DefaultActorFactory` calls `Activator.CreateInstance(Type, object[])` whose binder searches public constructors; pattern is followed by [test/Actors/Runtime/TestActor.cs#L16](test/Actors/Runtime/TestActor.cs#L16) and [test/Actors/DependencyInjectionTests.cs#L63](test/Actors/DependencyInjectionTests.cs#L63)).

**opus — Insist**: The test never instantiates `LocalActor`. `typeof(LocalActor)` is only passed to `ActorTypeInformation.Get(...)` to construct an `ActorService`; `DefaultActorFactory.CreateActor` is never invoked. `gpt`'s concern is valid in the general case for actors actually instantiated by `DefaultActorFactory`, but that condition does not hold here, so per [csharp.instructions.md](.github/instructions/csharp.instructions.md) (*"Make member visibility specifiers represent the actual member visibility"*), drop `public` from the constructor at [test/Actors/Remoting/Runtime/ActorServiceRemotingListenerTest.cs#L70](test/Actors/Remoting/Runtime/ActorServiceRemotingListenerTest.cs#L70).

A human reviewer should decide whether to (a) drop `public` to satisfy the visibility rule (test still compiles and passes), or (b) keep `public` for consistency with the other test actor patterns ([TestActor.cs](test/Actors/Runtime/TestActor.cs), [DependencyInjectionTests.cs](test/Actors/DependencyInjectionTests.cs)) and to leave a safety margin if a future change starts activating `LocalActor` through the actor runtime.
