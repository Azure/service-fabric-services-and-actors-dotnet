#### ❓ Needs Human Review — Over-split `Constructor` tests

Reported by: `opus`. Cross-check: `gpt` Agree, `gemini` Disagree. After cross-check, `opus` insists.

> [test/Actors/Remoting/V2/Client/ActorServicePartitionClientTest.cs](test/Actors/Remoting/V2/Client/ActorServicePartitionClientTest.cs#L40-L57) splits initialization across six `[Fact]` methods (`StoresActorId`, `PassesServiceUriToBase`, `PassesRemotingClientFactoryToBase`, `PassesListenerNameToBase`, `DerivesPartitionKeyFromActorId`, `UsesDefaultTargetReplicaSelector`). `test.instructions.md` says "a constructor storing two parameters in two fields should have a single test with two assertions" and "Don't separate tests for sequential product code", and the canonical example uses a single `InitializesProperties` method holding multiple `Assert` calls. The SUT constructor at [src/Actors/Remoting/V2/Client/ActorServicePartitionClient.cs](src/Actors/Remoting/V2/Client/ActorServicePartitionClient.cs#L23-L38) is sequential property/base initialization — one logical aspect.
>
> Suggested replacement:
> ```csharp
> [Fact]
> public void InitializesProperties()
> {
>     Assert.Same(actorId, sut.ActorId);
>     Assert.Same(serviceUri, sut.ServiceUri);
>     Assert.Same(remotingClientFactory.Object, sut.Factory);
>     Assert.Same(listenerName, sut.ListenerName);
>     Assert.Equal(actorId.GetPartitionKey(), sut.PartitionKey.Value);
>     Assert.Equal(TargetReplicaSelector.Default, sut.TargetReplicaSelector);
> }
> ```

**Cross-check — gpt (Agree)**: "The base properties asserted by the tests are plain constructor-stored values exposed by `ServicePartitionClient`. The applicable testing rule is direct here: each test should verify one logical aspect, multiple assertions are OK for the same aspect, and tests should not be split for sequential product code. These six assertions describe the single logical aspect 'constructor initializes observable properties.'"

**Cross-check — gemini (Disagree)**: "The `test.instructions.md` document does not prescribe consolidating constructor assertions into a single `InitializesProperties` test. Splitting individual constructor behaviors into their own `[Fact]` methods provides clarity and aligns with the typical xUnit patterns used throughout this codebase."

**opus response (Insist)**: "test.instructions.md explicitly states both rules: the direct rule 'Don't separate tests for sequential product code. For example, a constructor storing two parameters in two fields should have a single test with two assertions' and the canonical `FooTest.Constructor.InitializesProperties` example bundling multiple `Assert.Equal` calls into a single `[Fact]` with the comment 'Initialization is a logical aspect of the constructor(s). Also, testing it for each member separately creates a significantly larger number of tests.' The SUT constructor does exactly what the rule addresses: sequential storage/forwarding of parameters plus a trivial partition-key derivation — no branching. Gemini's claim that the document doesn't prescribe this is factually wrong."

