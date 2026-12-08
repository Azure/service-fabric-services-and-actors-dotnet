### ❓ Unwrap single-Setup `Mock<IServiceRemotingMessageSerializationProvider>` to `Mock.Of<T>()`

Reported by Opus (💡); cross-check split — Gemini Agree, GPT Disagree.

Opus, on re-evaluation, insists: [moq.instructions.md](.github/instructions/moq.instructions.md) directly addresses this case — *"Use unwrapped `T` variables when mocked objects are mostly passed through, with no or rare usage of `Mock<T>` calls in the arrange/assert blocks."* The pass-through with a single `Mock.Get(...).Setup(...)` matches exactly. GPT''s counter is that `Mock.Get(serializationProvider).Setup(...)` is more verbose for a one-Setup fixture and the rule shouldn''t force unwrapping here. Human reviewer should decide whether the single fixture-constructor Setup qualifies as "rare" enough to warrant the unwrapped form.
