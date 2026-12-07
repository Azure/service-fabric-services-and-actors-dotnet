#### ❓ Random Interface ID — `fuzzy.Int32()` can collide with registered IDs

**Reporter:** gpt

[ActorRemotingSerializationManagerTest.cs](test/Actors/Remoting/V2/ActorRemotingSerializationManagerTest.cs#L105) uses an unconstrained random `int` as an interface ID assumed not to be registered:

```csharp
int interfaceId = fuzzy.Int32();
```

`ActorRemotingSerializationManager.GetInterfaceDetails` checks `ActorCodeBuilder` first, then delegates to `ServiceRemotingMessageSerializersManager`, which checks `ServiceCodeBuilder`; both stores are static and keyed by `int`. If the fuzzed value collides with any registered actor or service interface ID in the shared test process, the test stops proving the not-registered path. Suggested fix: derive a value from a known registered ID and verify it's absent from both stores. See [.github/instructions/fuzzy.instructions.md](.github/instructions/fuzzy.instructions.md).

**Cross-check:**
- **gemini — Agree**: Directly violates "Derive 'different' values rather than generating them independently."
- **opus — Disagree**: Collision in 2³² space is negligible; existing `Assert.Contains(interfaceId.ToString(), ...)` would surface a real failure rather than a silent false pass; "Derive different values" guideline applies to small domains.

**Author response (gpt) — Insist:** Test explicitly asserts "not registered," but reads ID from independent `fuzzy.Int32()` against static process state. Collision causes environmental failure rather than product-behavior failure. Author notes the exact proposed fix is not perfect either — a derived candidate should still be checked against `ActorCodeBuilder.TryGetKnownTypes` and `ServiceCodeBuilder.TryGetKnownTypes` — but the core principle stands.

#### ❓ Missing `Verify(..., Times.Once)` with `It.IsAny<>` on the delegation path

**Reporter:** opus

In [test/Actors/Remoting/V2/ActorRemotingSerializationManagerTest.cs](test/Actors/Remoting/V2/ActorRemotingSerializationManagerTest.cs#L74-L91) (`CreateSerializers.DelegatesToBaseWhenInterfaceIdIsNotActorEventSubscriptionId`), the test `Setup`s the request/response factory calls and asserts `Same` on returned serializers, but doesn't rule out duplicate or extra calls on `serializationProvider`. Per [.github/instructions/moq.instructions.md](.github/instructions/moq.instructions.md#L116-L117): *"Use `It.IsAny()` in `.Verify(.., Times.Once)` rather than specific arguments to verify that dependency is not called with unexpected arguments."* Add:

```csharp
serializationProvider.Verify(_ => _.CreateRequestMessageSerializer(It.IsAny<Type>(), It.IsAny<IEnumerable<Type>>(), It.IsAny<IEnumerable<Type>>()), Times.Once);
serializationProvider.Verify(_ => _.CreateResponseMessageSerializer(It.IsAny<Type>(), It.IsAny<IEnumerable<Type>>(), It.IsAny<IEnumerable<Type>>()), Times.Once);
```

**Cross-check:**
- **gpt — Agree**: Existing assertions don't rule out duplicate or extra calls; base path calls each factory exactly once.
- **gemini — Disagree**: Claimed the cited rule is "hallucinated" and that `Verify` on top of `Setup` is redundant because `Assert.Same` already proves invocation.

**Author response (opus) — Insist:** The cited rule is verbatim at [moq.instructions.md L116-117](.github/instructions/moq.instructions.md#L116-L117). The canonical "Non-void methods" example in that file shows `Setup` with specific args + `Assert.Same` + `Verify(..., It.IsAny<>(), Times.Once)`. `Assert.Same` proves the dependency was invoked at least once with the returned instance but doesn't rule out a second call with different arguments whose result is discarded.
