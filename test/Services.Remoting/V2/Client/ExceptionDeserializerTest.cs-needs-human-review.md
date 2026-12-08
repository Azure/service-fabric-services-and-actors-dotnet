#### ❓ Needs Human Review — Extract duplicated arrange/extract into nested-class fields/ctor (opus)

There is repeated arrange + extract logic (`originalException = new ...(fuzzy.String())`, `exceptionSerializer.BuildRemoteException`/`SerializeRemoteException`, `Flatten().InnerException`) across the `ConvertRemoteException` and `DeserializeRemoteExceptionAndThrowAsync` tests. opus proposed moving the entire common shape into nested-class fields/constructors per the `FooTest.Equals` example in `test.instructions.md`. gpt disagreed with the *shape* — agreeing duplication is real, but arguing that moving assertion mechanics like `Flatten().InnerException` into the fixture hides behavior and that distinct branch inputs are partially load-bearing; gpt preferred a smaller helper method or narrower field restructuring. opus insisted, citing the prescriptive example and that `Flatten().InnerException` is a mechanical accessor identical in every test. gemini agreed with opus. A human should pick the consolidation shape — full fixture extraction vs. a helper method — keeping the per-test distinction (concrete exception type and expected inner type) prominent.

#### ⚠️ Style — Use `out _` discards in `Verify` calls (gemini; cross-confirmed by gpt) — *coder refused*

Coder reports this cannot be applied: Moq's `Verify` takes an `Expression<Action<T>>`, and C# disallows discards inside expression trees (`CS8207: An expression tree may not contain a discard`). Both `out _` and `out Exception _` fail to compile. The existing `Exception ignored;` local is the standard workaround for `out` parameters inside Moq `Setup`/`Verify` expression-tree lambdas.


#### ⚠️ Test Strength — Use `Assert.IsType<T>` instead of hard-casting *(invalid; rule forbids it)*

Reviewer (`gemini`, cross-confirmed by `gpt`) repeatedly suggests replacing explicit casts with `Assert.IsType<T>` in [test/Services.Remoting/V2/Client/ExceptionDeserializerTest.cs](test/Services.Remoting/V2/Client/ExceptionDeserializerTest.cs). This contradicts an explicit rule in [.github/instructions/test.instructions.md](.github/instructions/test.instructions.md): *"Don't use `Assert.IsAssignableFrom<T>()` or `Assert.IsType<T>()`. Compiler verification of inheritance is sufficient in most cases; it shouldn't be tested separately. To test SUT's inherited APIs, use type casting instead."* The change was applied once (commit 73bfa46f) then reverted. Do not apply.


#### ❓ Test Strength — Use `Fuzzy` for the garbage stream bytes

Around `byte[] garbage = [0x01, 0x02, 0x03, 0x04]` in `ThrowsServiceExceptionWrappingDeserializationFailureWhenStreamIsNotDeserializable`, the hard-coded payload could be replaced with `fuzzy.Array(fuzzy.Byte)`.

- **Opus (Insist):** Hard-coded bytes imply significance to the reader (length, ordering, specific values) when none exists. The probability of `fuzzy.Array(fuzzy.Byte)` producing a valid `RemoteException2` binary-XML stream is effectively zero.
- **GPT (Disagree):** The test's intent is specifically "stream is not deserializable", and a fixed 4-byte invalid payload deterministically documents that intent. The SUT catches deserialization failures and wraps them, so stable invalid bytes are a reasonable choice.

A human reviewer should decide whether deterministic invalidity or fuzzed arbitrary-bytes better expresses intent here.


#### ❓ Needs Human Review — Missing argument-validation tests

`ExceptionDeserializer` constructor stores `convertors` without validation; `ConvertRemoteException` and `DeserializeRemoteExceptionAndThrowAsync` dereference arguments without null checks.

- **`opus` (Insist):** `test.instructions.md` (lines 389-392, 472-487) requires explicit tests for missing argument validation as documentation of SUT bugs via `[Fact(Explicit = true)] // TODO: SUT bug.`. The Explicit attribute keeps CI green.
- **`gpt` (Agree):** Cites `csharp.instructions.md` (argument dereferences should not surface NRE) plus the SUT-bug pattern. Recommends Explicit-marked tests.
- **`gemini` (Disagree):** User explicitly excluded SUT bug fixes; CI-breaking tests inappropriate.

Human reviewer: decide whether to add `[Fact(Explicit = true)]` SUT-bug tests now, or defer to a separate change.


#### ❓ Needs Human Review — Empty-vs-null `InnerExceptions` test pair

`InvokesConvertorOverloadWithoutInnerWhenInnerExceptionsIsNull` and `…IsEmpty` have identical arrange/setup/verify shapes. Both inputs hit the same `!= null && Count > 0` short-circuit in `FromServiceException`/`FromRemoteException2`.

- **opus (Insist):** Per `test.instructions.md` ("If one test can never fail without the other also failing, one of these tests duplicates the other" and the redundant-guard carve-out), both tests fail together on any meaningful mutation. Consolidate via `[Theory]` parameterized over `null` and `[]` to keep both wire shapes exercised while eliminating duplicated test bodies.
- **gpt (Agree, qualified):** Consolidate via `[Theory]` rather than delete, because `null` and `[]` are distinct serialized wire shapes worth keeping documented.
- **gemini (Disagree):** The two operands of `&&` exercise two different execution paths; per `test.instructions.md` ("Create a separate test for each logical branch... Every independently reachable logical branch"), they should remain separate.

Human reviewer: treat the `&&` operands as independently-reachable branches requiring two tests (gemini), or as a redundant guard whose observable behavior is identical and should be a single `[Theory]` (gpt + opus)?


#### ❓ Needs Human Review — Times.Never symmetry on already-aggregate tests

ReturnsConvertedExceptionAsIsWhenAlreadyAggregateException and ThrowsConvertedExceptionAsIsWhenAlreadyAggregateException verify only the no-inner convertor overload with `Times.Once`. Sibling `InvokesConvertorOverload…` tests bound both inner-exception overloads with `Times.Never`. Suggestion: add `Times.Never` verifies for the two inner-exception overloads in the already-aggregate tests.

- **Opus (insist):** `moq.instructions.md` mandates verifying dependencies are not called unexpectedly; the already-aggregate inputs have no `InnerExceptions`, so the inner-exception overloads must not be touched — that's an observable property of the wrapping branch worth pinning. The sibling tests already establish the pattern.
- **GPT (disagree):** Overload-routing is already directly covered by the overload-specific sibling tests; adding the assertions here mixes overload-routing into the wrapping-branch test, contrary to the "single logical aspect" guideline.
- **Gemini (agree):** Explicit `Times.Never` on unused overloads strengthens the test and matches the pattern in sibling tests.

Human reviewer should decide whether the extra `Times.Never` verifies belong in these tests.


#### ❓ Needs Human Review — Async pass-through assertion: `Assert.Equal` vs `Assert.Same`

Latest reviewer reports ThrowsOriginalServiceExceptionWhenNoConvertorHandlesIt uses `Assert.Equal(serialized.Data, svcEx.ActualExceptionData)` and recommends changing to `Assert.Same` to mirror the sync test. This contradicts an earlier cross-checked finding that explicitly required keeping `Assert.Equal` here because the async path round-trips `RemoteException2` through `DataContractSerializer`, which produces a freshly allocated `Data` dictionary, so `Assert.Same` would over-specify and fail.

A human should confirm whether the DCS round-trip actually allocates a new dictionary at runtime (and therefore `Assert.Equal` is correct) or whether `Assert.Same` should be applied.


#### ❓ Needs Human Review — Async permutation tests: branch coverage vs. redundancy

Reviewers oscillate on whether `DeserializeRemoteExceptionAndThrowAsync` should mirror every convertor-routing permutation of `ConvertRemoteException` (single-inner, multi-inner, decline, throw).

- An earlier cross-checked finding required adding these tests, citing `test.instructions.md`: *"Test every branch of the target, including branches in other SUT members it invokes. … The target's tests must cover every branch its SUT callees take, even when those branches also surface in the callees' own tests."* Both members independently invoke `FromRemoteException2 -> FromServiceException` (the async method does not delegate to the sync one), so each must cover the shared callee's branches.
- A later cross-checked finding declared the same tests redundant integration tests and asked for their removal, citing the "Avoid Integration Tests" guideline.

A human should pick the controlling rule.

#### ❓ Needs Human Review — `CreateDefault` tests: white-box vs. behavioral

Reviewers oscillate on how to test `ExceptionDeserializer.CreateDefault`.

- One cross-checked finding ("Test Isolation — CreateDefault tests verify concrete dependency behavior") required moving from behavioral assertions (driving `ConvertRemoteException` with RemoteException2 inputs that depend on concrete SystemExceptionConvertor/FabricExceptionConvertor behavior) to direct Inspector-based assertions on the private `convertors` list, citing `test.instructions.md` *"Don't test the behavior of SUT's dependencies."*
- A later cross-checked finding required the opposite — moving back to behavioral assertions through `ConvertRemoteException`, citing `inspector.instructions.md` *"Don't access private members when alternatives exist."*

A human should resolve the conflict between the test-isolation rule and the no-private-access rule for this specific case.


#### ❓ Needs Human Review — Malformed test: assert exact `NullReferenceException` type or weaken to behavior shape

Reviewers oscillate on whether the malformed-`RemoteException2` tests should assert the exact wrapped exception type.

- One cross-checked finding ("Test fragility — couples to an internal NRE bug") required dropping `Assert.Equal(typeof(NullReferenceException).FullName, ...ActualExceptionType)` and replacing it with shape/message-template assertions, because the NRE is an incidental SUT bug; a legitimate future fix (null-skip or `ArgumentNullException`) would silently break those tests.
- A later cross-checked finding ("Malformed remote-exception tests do not verify the wrapped exception type") required the opposite — adding `Assert.Equal(typeof(NullReferenceException).FullName, ...)` because the malformed input is deterministic and the current `Assert.NotEmpty`/`Assert.Contains` pair is trivially satisfiable.

A human should pick which rule controls: "test SUT behavior, not internal mechanics" (drop the type assertion) vs. "use the strongest assertion possible against deterministic inputs" (add it back).
