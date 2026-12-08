#### ❓ Needs Human Review — Cover `IsValid` transition in `Abort` (reported by gpt)

**Original finding (gpt):** `Abort` is left fully explicit, but the SUT-owned first statement (`IsValid = false`) executes before the delegate to `FabricTransportClient.Abort()`. Add an executable test that arranges a null/uninitialized transport client, invokes `Abort`, swallows the expected low-level failure, and asserts `sut.IsValid == false`.

**Cross-check:**
- `gemini` — *Agree*: `IsValid = false` assignment precedes the transport call; catching the dereference exception allows verifying the state transition.
- `opus` — *Disagree*: relies on null-field NRE as a side door, couples to implementation details, and uses an "expected low-level failure" pattern not endorsed by the test instructions; the current `[Fact(Explicit = true)]` with TODO is appropriate.

**Author response (gpt) — Insist** (with refinement): `IsValid` is a public property consumed by `FabricTransportServiceRemotingClientFactoryImpl.ValidateClient`, so the transition is externally meaningful, not private state. The test should be framed strictly as covering the `IsValid` transition (not the transport abort). Tests in this file already construct the SUT with null transport dependencies, so the limitation is consistent with the existing pattern. A product seam is still needed to verify the delegated `FabricTransportClient.Abort()`.

**Recommendation:** Human reviewer should decide whether relying on a downstream NRE to assert the pre-NRE state transition is acceptable in this codebase, or whether the explicit `[Fact(Explicit = true)]` with TODO better matches the instruction-driven preference for behavioral tests over implementation-detail-coupled coverage.

#### ❓ Missing method parameter fields in `OpenAsync` and `RequestResponseAsync` — reported by gemini, gpt agreed, opus disagreed; gemini insists

**Gemini''s original finding:** Per [.github/instructions/test.instructions.md](.github/instructions/test.instructions.md) ("Create fields for method parameters in the nested test classes to help the reader understand the method parameters and their types" and "When testing an interface method use the interface parameter names"), the nested `OpenAsync` class should define `readonly CancellationToken cancellationToken = new();` and the nested `RequestResponseAsync` class should define `readonly IServiceRemotingRequestMessage requestRequestMessage = Mock.Of<IServiceRemotingRequestMessage>();` (the interface parameter name from `IServiceRemotingClient`, not the implementation''s `remotingRequestRequestMessage`).

**gpt cross-check (Agree):** Confirmed `OpenAsync` accepts `CancellationToken cancellationToken` at [src/Services.Remoting/V2/FabricTransport/Client/FabricTransportServiceRemotingClient.cs](src/Services.Remoting/V2/FabricTransport/Client/FabricTransportServiceRemotingClient.cs#L101-L103) and that the interface parameter is `requestRequestMessage` at [src/Services.Remoting/V2/Client/IServiceRemotingClient.cs](src/Services.Remoting/V2/Client/IServiceRemotingClient.cs#L22-L23). The instruction rule explicitly requires interface parameter names.

**opus cross-check (Disagree):** Both tests are `Explicit` `throw new NotImplementedException()` placeholders, so the fields would be unused. The companion `Abort` nested class in the same file declares no field. The argument-null test reflects on `sut.Method(...).Parameter<...>().Name` and asserts the implementation name `remotingRequestRequestMessage`, so introducing a `requestRequestMessage` field would create dissonance with that assertion.

**gemini''s response (Insist):**
1. The `Abort` precedent is factually invalid — `Abort()` takes zero parameters, so there is nothing to declare; this is not analogous.
2. `SendOneWay` in the same file is also an `[Fact(Explicit = true)]` placeholder and yet correctly declares its parameter field.
3. "Inert documentation" is the explicit purpose of the rule per `test.instructions.md`: *"Create fields for method parameters in the nested test classes to help the reader understand the method parameters and their types."*
4. The reflection-based assertion asserting the SUT''s implementation parameter name is independent of the parameter field; the field documents the *interface contract*, while the assertion validates the *implementation''s* `ArgumentNullException`. The instruction explicitly anticipates this split: *"While the SUT implementation of the interface may use different parameters, it should be tested through the interface, so the interface parameter names apply."*

A human reviewer should resolve whether parameter fields should be added to `Explicit + throw` placeholder tests where the fields would be unreferenced by the (intentionally minimal) test body, and confirm the correct interface-vs-implementation naming policy for this case.
