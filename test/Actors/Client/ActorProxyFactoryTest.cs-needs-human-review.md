### ⚠️ Inspector — Name-based filter where a unique type-based filter exists *(reported by Opus, cross-checks Agree from Gemini and GPT)*

In `test/Actors/Client/ActorProxyFactoryTest.cs` `SubstitutesWrappedMessageStackListenerNameWhenOverrideDefaultIsSetForV2_1` invokes the SUT's private method via a string filter:

`csharp
sut.Method("OverrideDefaultListenerName").Invoke(RemotingClientVersion.V2_1);
`

The SUT's other private methods have distinct delegate signatures (`Func<Type, ActorRemotingProviderAttribute>`, `Func<Type, IActorProxyFactory>`, `Func<string, string>`), so `OverrideDefaultListenerName(RemotingClientVersion)` is the only `Action<RemotingClientVersion>` on the type. Per `inspector.instructions.md`: *"Prefer type-based filters"* and *"Use name-based filters as a last resort"*.

**Action:** Replace with a type-based filter:

`csharp
sut.Method<Action<RemotingClientVersion>>().Invoke(RemotingClientVersion.V2_1);
`

**Coder report:** `sut.Method<Action<RemotingClientVersion>>()` (with and without `Declared()`) throws `ArgumentException: Cannot bind to the target method because its signature is not compatible with that of the delegate type` at runtime. Inspector 0.3.12's `MethodTypeFilter` iterates all instance methods and calls `Delegate.CreateDelegate(..., throwOnBindFailure: false)` on each. That call still throws (rather than returning null) for `ActorProxyFactory`'s open generic `CreateActorProxy<TActorInterface>` overloads, so `Single()` never completes. Likely related to existing https://github.com/olegsych/inspector/issues/5.

### ❓ Needs Human Review — Redundant assertion in `DoesNothingWhenProxyFactoryWasNeverCreated`

**Reported by `opus`, agreed by `gpt`, disagreed by `gemini`; `opus` insisted after cross-check.**

`csharp
public void DoesNothingWhenProxyFactoryWasNeverCreated()
{
    var sut = new ActorProxyFactory();
    sut.Dispose();
    Assert.Null(sut.Field<Remoting.V2.Client.ActorProxyFactory>().Value);
}
`

**`opus` (original):** `Dispose()` cannot transition `proxyFactoryV2` from null to non-null; the `Assert.Null` asserts a precondition that already held. Per `test.instructions.md` the single logical aspect under test is "does not throw when `proxyFactoryV2` is null."

**`gpt` (Agree):** The extra assertion reads a private field after the call, which conflicts with `inspector.instructions.md` guidance to avoid private-member access when alternatives exist.

**`gemini` (Disagree):** The post-condition guarantees that `Dispose()` didn't accidentally trigger instantiation just to clean it up. `test.instructions.md` explicitly allows multiple assertions per logical aspect.

**`opus` (Insist):** Gemini's "post-condition" framing doesn't hold — there is no code path in `Dispose()` that could instantiate the field, so the assertion verifies nothing. The "defense against future SUT changes" rationale is precisely what `inspector.instructions.md` prohibits ("Don't use name-based filters as defense against future SUT changes… violates the Fail Fast principle"); the same reasoning applies to speculative private-field reads. The "multiple assertions allowed" rule doesn't license assertions that verify nothing.

**Action for human reviewer:** Decide whether the `Assert.Null(sut.Field<…>().Value)` line should be removed (treating it as redundant per `inspector.instructions.md`) or kept as a defensive post-condition.

### ❓ Needs Human Review — Lazy-init tests rely on broad `try { ... } catch { }`

**Reported by opus, agreed by gemini and gpt.**

`LazilyCreatesV2ProxyFactoryFromDefaultProviderAndForwardsRetrySettings` and `SubstitutesDefaultListenerNameWhenLazyInitOverrodeItAndCallerSuppliedNull` wrap `sut.CreateActorProxy<IFactoryTestActor>(...)` in `try { ... } catch { }`. The runtime-tolerance rationale is sound, but a regression that crashes *after* `proxyFactoryV2` is assigned would pass silently while one that crashes *before* would surface as `Assert.NotNull(v2)` failure.

**gemini (Agree):** Naked `catch { }` masks unrelated regressions (e.g., an unexpected `NullReferenceException` after `proxyFactoryV2` assignment); tests should catch only the specific runtime-missing exception type.

**gpt (Agree, with caveat):** The runtime-dependent failure path runs through `GetOrSetProxyFactory` → V2 `createServiceRemotingClientFactory` → `FabricTransportActorRemotingProviderAttribute`. The proposed narrower types may not be the right boundary because the path runs through Fabric transport rather than reflection. Would prefer avoiding the environment-dependent provider path entirely, or catching only a documented set of expected environment exceptions.

**Why human review:** The trade-off was reached by prior iteration (`Assert.ThrowsAny<Exception>` → `try/catch`) to make tests pass on Windows Release; choosing the right exception filter requires environment knowledge none of the models could fully verify from static analysis.
