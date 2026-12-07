### ❓ Needs Human Review — Mock injected value uses same concrete type as SUT fallback (Gemini)

`readonly ActorRemotingProviderAttribute expectedRemotingProvider = new FabricTransportActorRemotingProviderAttribute();` uses the exact concrete type the SUT instantiates on the fallback path. Per [moq.instructions.md](.github/instructions/moq.instructions.md) ("Use unique/generated argument and return values instead of passing well-known values… that could also be used by the product code unexpectedly"), Gemini and Opus recommend swapping to `new TestActorRemotingProviderAttribute()`.

Cross-check — Opus (Agree): "Moq guideline explicitly says…; `TestActorRemotingProviderAttribute` already exists in the file and is the natural choice." GPT (Disagree): "The tests already use `Assert.Same`, and the fallback `new` produces a different reference, so wrong-instance returns would fail — changing improves clarity but is not required to prove the mock value was returned."

Author response (Gemini, Insist): "If the SUT was ever optimized to cache default attribute instances (e.g., `FabricTransportActorRemotingProviderAttribute.Default`), the `Assert.Same` check would suddenly pass spuriously if the SUT fell back. `TestActorRemotingProviderAttribute` safely isolates the test from any internal SUT caching semantics and matches the moq guideline literally."

A human reviewer should decide whether to apply the change defensively or accept the current `Assert.Same`-based safety net.

### ⚠️ Weak type assertion — Use `Assert.IsType<T>` instead of comparing `Type` instances (recurring)

Reported by **gemini** (💡) and **opus** (⚠️); elevated to ⚠️ Should Fix per multi-model agreement.

In the three fallback tests at [test/Actors/Remoting/ActorRemotingProviderAttributeTest.cs](test/Actors/Remoting/ActorRemotingProviderAttributeTest.cs#L131-L156), the assertion is:

```csharp
Assert.Same(typeof(FabricTransportActorRemotingProviderAttribute), result.GetType());
```

[moq.instructions.md](.github/instructions/moq.instructions.md) requires "Use strongest xUnit assertions available." xUnit ships a dedicated assertion for "object's runtime type is exactly `T`":

```csharp
Assert.IsType<FabricTransportActorRemotingProviderAttribute>(result);
```

**Iterator note:** This contradicts a previously-addressed finding (commit replacing `Assert.IsType<T>` with `Assert.Same(typeof(T), result.GetType())`) and the explicit rule in [.github/instructions/test.instructions.md](.github/instructions/test.instructions.md#L520): *"Don't use `Assert.IsAssignableFrom<T>()` or `Assert.IsType<T>()`."* A human reviewer should decide whether to update the instruction or keep the current assertion.

### 💡 Explicit `IDisposable.Dispose()` is unnecessary here (recurring)

Reported by **opus** (💡); cross-checked: **gemini Agree**, **gpt Agree**.

In [test/Actors/Remoting/ActorRemotingProviderAttributeTest.cs](test/Actors/Remoting/ActorRemotingProviderAttributeTest.cs#L51-L52):

```csharp
void IDisposable.Dispose() =>
    typeof(ActorRemotingProviderAttribute).Field<Assembly>().Set(Assembly.GetEntryAssembly());
```

[test.instructions.md](.github/instructions/test.instructions.md) prescribes explicit `IDisposable.Dispose()` only when the SUT has a `Dispose()` method that would conflict with the nested test class name `Dispose`. The SUT (`ActorRemotingProviderAttribute`) has no `Dispose` member and the nested class is `GetProvider`, not `Dispose`, so there is no naming conflict to resolve.

**Iterator note:** This contradicts a previously-addressed finding that required converting `public void Dispose()` to `void IDisposable.Dispose()` per [test.instructions.md](.github/instructions/test.instructions.md) and [csharp.instructions.md](.github/instructions/csharp.instructions.md) ("When `public` visibility is required by the implicit implementation of an interface method, implement it explicitly instead"). A human reviewer should reconcile.
