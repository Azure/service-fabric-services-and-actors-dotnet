#### ❓ Needs Human Review — moq.instructions.md unwrapped `T` for the pass-through factory mock *(reported by Gemini; GPT agreed with a corrected rewrite; Opus disagreed; Gemini insisted)*

At [test/Actors/Client/ActorProxyTest.cs](test/Actors/Client/ActorProxyTest.cs#L31-L33):

```csharp
Mock<IServiceRemotingClientFactory> factory = new() { DefaultValue = DefaultValue.Mock };
client = new ActorServicePartitionClient(factory.Object, fuzzy.Uri(), fuzzy.ActorId());
```

`factory` is a `Mock<T>` local with no `Setup`/`Verify` calls; per [moq.instructions.md](.github/instructions/moq.instructions.md): *"Use unwrapped `T` variables when mocked objects are mostly passed through, with no or rare usage of `Mock<T>` calls in the arrange/assert blocks."*

Suggested rewrite (from GPT cross-check, replacing Gemini's original inline rewrite which did not actually produce an unwrapped `T` variable):

```csharp
IServiceRemotingClientFactory factory = new Mock<IServiceRemotingClientFactory> { DefaultValue = DefaultValue.Mock }.Object;
client = new ActorServicePartitionClient(factory, fuzzy.Uri(), fuzzy.ActorId());
```

**Cross-check disagreement (Opus):** The rule's canonical unwrapped form is `Mock.Of<T>()`, which does not accept `DefaultValue = DefaultValue.Mock`. Keeping a `Mock<T>` named variable is the cleanest way to satisfy the separate "Enable default implementations explicitly" rule in the same instructions file, whose example also uses `new Mock<T> { DefaultValue = DefaultValue.Mock }`.

**Author response (Gemini, Insist):** The GPT rewrite declares `factory` as `IServiceRemotingClientFactory` (the unwrapped `T`), so it does satisfy the rule. The "Enable default implementations explicitly" example demonstrates the mechanics of `DefaultValue.Mock`; it is not an exception to the variable-typing rules. Chaining `.Object` resolves `Mock.Of<T>()`'s limitation while keeping the local variable as `T`.

Human reviewer should decide whether the `DefaultValue.Mock` mechanic justifies retaining the `Mock<T>` variable form, or whether the unwrapped `T = ...Object` chain is preferred.
