#### ❓ Needs Human Review — `sut` field type: concrete vs. interface

Reported by **gemini**. Cross-check: **opus** Agree, **gpt** Disagree. Author insists after cross-check.

**Gemini (original):** Per `test.instructions.md`, the `sut` type should be the primary interface of the SUT. `FabricTransportActorServiceRemotingListener` is consumed in production as an `IServiceRemotingListener`, so the field at [test/Actors/Remoting/V2/FabricTransport/Runtime/FabricTransportActorServiceRemotingListenerTest.cs#L20](test/Actors/Remoting/V2/FabricTransport/Runtime/FabricTransportActorServiceRemotingListenerTest.cs#L20) should be statically typed to the interface even though the initializer still uses the concrete class via `Type<FabricTransportActorServiceRemotingListener>.Uninitialized()`.

**Opus (Agree):** The rule keys off how the SUT is consumed in production, not how the current (explicit/NotImplemented) tests use the field. `FabricTransportActorServiceRemotingListener` is registered with Service Fabric and consumed as `IServiceRemotingListener` — that's the whole point of the type. The user's scope caveat covers SUT product code, not test-side typing.

**GPT (Disagree):** The rule in [.github/instructions/test.instructions.md](.github/instructions/test.instructions.md) is conditional ("If the SUT implements and is consumed through a specific interface…"). The actual non-explicit tests instantiate `new FabricTransportActorServiceRemotingListener(...)` directly and assert `ArgumentNullException`; they do not consume the SUT through `IServiceRemotingListener`. The same file separately prescribes nested `sut` fields for testing the interfaces a SUT implements — that points toward using an `IServiceRemotingListener`-typed nested `sut` when/if behavior tests are added, not changing this top-level constructor-test fixture. Given the user's out-of-scope note, this is not a Should Fix.

**Gemini (Insist):** "Is consumed" broadly refers to production usage, not what current tests invoke. The `TraceTest` running example in `test.instructions.md` types its top-level `sut` to the primary interface (`readonly ITrace sut;`) while its `Constructor` nested class instantiates the concrete type directly to assert `ArgumentNullException`s — exactly the situation here. Typing the `sut` to the interface fulfills the directive that `sut` acts as design documentation describing SUT usage.

A human should decide whether to retype the field to `IServiceRemotingListener`.
