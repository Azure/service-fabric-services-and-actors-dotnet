#### ❓ Cross-member dependency — `IdUtil.ComputeIdWithCRC` invocations in `TryGetKnownTypes_Int32_InterfaceDetails`

Reported by: **Gemini** (insisted after cross-check); supported by **Opus** during cross-check; disputed by **GPT**.

- [test/Actors/Remoting/V2/Builder/ActorCodeBuilderTest.cs](test/Actors/Remoting/V2/Builder/ActorCodeBuilderTest.cs#L116)
- [test/Actors/Remoting/V2/Builder/ActorCodeBuilderTest.cs](test/Actors/Remoting/V2/Builder/ActorCodeBuilderTest.cs#L128)

**Original finding (Gemini):** `IdUtil.ComputeIdWithCRC(typeof(...))` is used to derive the `interfaceId` argument in both the "unknown" and "known" branches of `TryGetKnownTypes_Int32_InterfaceDetails`. Replace with hardcoded id constants tied to the test interface types.

**Cross-check — Opus (Agree):** The sibling test `GetOrCreateMethodDispatcher.ReturnsDispatcherWithInterfaceIdComputedWithCRC` already uses the hardcoded literal `1273345274` (line 49), confirming the pattern is feasible and established in this file. Replacing the helper calls removes coupling to `IdUtil`.

**Cross-check — GPT (Disagree):** `test.instructions.md`'s rule about minimizing cross-member dependencies refers to other-member calls "inside an assertion". These `IdUtil.ComputeIdWithCRC` calls are not in assertions — they form the SUT input. The assertions themselves check `found`, `interfaceDetails`, and `ServiceInterfaceType`. Hardcoding would re-assert the CRC literal already covered by the dispatcher test, increasing fragility.

**Author response (Gemini, Insist):** Using `IdUtil.ComputeIdWithCRC` to produce a test input violates another rule in `test.instructions.md`: *"Use literal values for test inputs, expected values, and SUT dependencies to make them explicit in code. Don't compute them or use helper functions to generate them."* Even outside an assertion, the helper hides the actual interface id and couples test setup to `IdUtil`'s implementation. Replacing it aligns with sibling tests already in this file.

**Recommendation for human reviewer:** Decide whether the "literal values for test inputs" rule governs SUT-input derivation in this case, or whether using `IdUtil.ComputeIdWithCRC` is the more honest expression that the test cares about "the id that matches this type" rather than a fragile constant. If the literal-input rule applies, replace the two computed expressions with the precomputed constants for the corresponding test interface types.

### ❓ Test isolation — `fuzzy.Int32()` / `fuzzy.String()` used as lookup keys against a process-wide static store

Reported independently by both `gpt` and `opus`.

- [test/Actors/Remoting/V2/Builder/ActorCodeBuilderTest.cs](test/Actors/Remoting/V2/Builder/ActorCodeBuilderTest.cs#L181)
- [test/Actors/Remoting/V2/Builder/ActorCodeBuilderTest.cs](test/Actors/Remoting/V2/Builder/ActorCodeBuilderTest.cs#L216)

`ReturnsFalseWhenInterfaceIdIsNotRegistered` and `ReturnsFalseWhenInterfaceNameIsNotRegistered` call `TryGetKnownTypes(fuzzy.Int32() / fuzzy.String(), out ...)` against `ActorCodeBuilder.InterfaceDetailsStore`, a process-wide static populated by every other test in this assembly (and other assemblies sharing the AppDomain). The `int` variant is the realistic flakiness risk: `fuzzy.Int32()` returns any value in the full `int` range, and `InterfaceDetailsStore` is keyed by CRC32 ids in [src/Services.Remoting/V2/Builder/InterfaceDetailsStore.cs](src/Services.Remoting/V2/Builder/InterfaceDetailsStore.cs#L27-L41) — a fuzzy value can collide with the id of any interface registered anywhere in the run, flipping `found` to `true` and failing both `Assert.False(found)` and `Assert.Null(interfaceDetails)`. The string variant has the same shape (lower practical probability). This conflicts with [.github/instructions/test.instructions.md](.github/instructions/test.instructions.md#L451) — "Tests should fail and succeed reliably."

Suggested fix: derive a value guaranteed not to be registered, e.g. introduce a fresh nested fixture interface `IUnregisteredById/NameActor` and use `IdUtil.ComputeIdWithCRC(typeof(...))` / `typeof(...).FullName` as the lookup key, with a comment noting the type is intentionally never passed to any `GetOrCreate*` entry point.

**Note (oleg/iterator):** This finding directly contradicts the previously addressed finding "⚠️ Method parameter fields missing for `TryGetKnownTypes` overloads" which removed `IUnregisteredByIdActor` / `IUnregisteredByNameActor` in favor of `fuzzy.Int32()` / `fuzzy.String()` fields. Human review required to decide which guideline takes precedence.
