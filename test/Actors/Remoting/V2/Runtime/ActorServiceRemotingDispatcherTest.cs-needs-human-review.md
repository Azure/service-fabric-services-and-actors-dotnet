### ❓ Needs Human Review — Explicit `private` keyword on base-class constructor
*(Reported by Gemini ⚠️; disagreed by GPT and Opus cross-checks; Gemini insisted on cross-check.)*

[ActorServiceRemotingDispatcherTest.cs](test/Actors/Remoting/V2/Runtime/ActorServiceRemotingDispatcherTest.cs#L39) declares the base test constructor as `private ActorServiceRemotingDispatcherTest()`.

Original (Gemini): `C# Guidelines — Omit optional visibility keywords. Type members are private by default. Remove the `private` keyword to align with [csharp.instructions.md](.github/instructions/csharp.instructions.md).`

Cross-check (Opus, Disagree): `[test.instructions.md](.github/instructions/test.instructions.md) explicitly states 'Keep the base class constructor `private`' because it discourages unintended inheritance. The test-specific guidance takes precedence.`

Cross-check (GPT, Disagree): `Same reasoning — test.instructions.md narrowly applies and overrides the general csharp rule.`

Author response (Gemini, Insist): `We can satisfy *both* instructions by simply removing the `private` keyword. [test.instructions.md](.github/instructions/test.instructions.md) confirms this exact approach in its own code example: `TraceTest() => sut = new Trace(...);` without any explicit visibility modifier. Removing the keyword aligns the code perfectly with all repository guidelines.`

The instructions text and example are in tension: the example at `test.instructions.md` line 80 omits the keyword, while line 162 says `Keep the base class constructor `private`.` Both interpretations are defensible. Human reviewer should clarify intent and apply consistently across the repo.

### ❓ Needs Human Review — Top-level nested test classes not in alphabetical order
*Reported by opus; cross-check GPT Agree, Gemini Disagree (claimed rule does not exist). Author insisted on cross-check, citing line 178 of test.instructions.md.*

The two `HandleRequestResponseAsync_*` overloads are ordered with `IServiceRemotingRequestContext_...` before `ActorRemotingDispatchHeaders_...`, which is reverse alphabetical. Gemini did not see the rule in the file. A human reviewer should verify the rule presence and apply consistently.

### ❓ Needs Human Review — `ThrowsMissingMethodExceptionWhenSubscriptionMethodIdIsUnknown` derivation
*Reported by opus as 💡; cross-check Gemini Agree, GPT Disagree. Author insisted with refinement.*

`int methodId = ActorEventSubscription.SubscribeMethodId + fuzzy.SByte().Between(1, 5);` followed by `if (methodId == ActorEventSubscription.UnSubscribeMethodId) methodId++;` only avoids collisions under the current relative layout of the two reserved ids. Recommendation under dispute: keep as-is, or replace with a derivation that explicitly excludes both reserved ids.

### ❓ Naming — Rename `diagnosticEvents` → `diagnostics`
*Reported by gemini; gpt disagree, gemini insisted.*

`diagnosticEvents` is not a SUT constructor parameter, so the "match SUT parameter names" rule does not apply. Per coding.instructions.md ("Shorten parameter and variable names to the minimum needed"), `diagnostics` matches the type `IDiagnostics` and the SUT internal field. Human judgment needed.

### ❓ Extraneous `// Method parameters` comments
*Reported by gemini; gpt and opus partly agree.*

The classes `HandleRequestResponseAsync_IServiceRemotingRequestContext_IServiceRemotingRequestMessage` and `HandleRequestResponseAsync_ActorRemotingDispatchHeaders_...` contain only method-parameter fields, so per test.instructions.md the `// Method parameters` comments at L65 and L327 should be removed. The L233 comment in `HandleRequestResponseAsync_SubscriptionRequest` is required because the class also has non-parameter fixture fields. Human reviewer should confirm.

### ❓ `capturedProxy` may be dereferenced as null before useful failure
*Reported by gpt; cross-check Agree from gemini, Disagree from opus; gpt insisted.*

In `Subscribe.DispatchesToActorManager`, `capturedProxy` is initialized to null and dereferenced after the act phase. If the SUT calls `SubscribeAsync` with wrong `ActorId`/`EventInterfaceId`, the callback never fires, `capturedProxy` stays null, and the assertion throws `NullReferenceException`. Suggested: do a specific `Verify(actorId, body.EventInterfaceId, It.IsAny<...>)` before dereferencing `capturedProxy`. Opus considers this redundant defensive code given the Setup pins specific args. Human reviewer should decide.

### ❓ `CancelsTrackedDispatchWhenCancellationRequested` is integration-shaped
*Reported by opus; cross-check gpt Agree, gemini Disagree; opus insisted.*

The test wires up two real concurrent calls through the SUT, observes a `TaskCanceledException`, and asserts `capturedToken.IsCancellationRequested`. It exercises the real `ServiceRemotingCancellationHelper` (not mocked) because the SUT lacks a seam to inject the helper (out of scope to add).

Two routes: (1) accept as the intentional integration point and add a marker comment; or (2) test the dispatcher interaction with a substituted helper and move helper coverage into `ServiceRemotingCancellationHelperTest`. Human reviewer should decide.

### ❓ Discarded cast vs Assert.IsType for response header
*Reported by gpt+opus; conflicts with previously-addressed finding.*

`_ = (ServiceRemotingResponseMessageHeader)result.GetHeader();` only verifies the type when the header is non-null; a null header also passes the cast. Reviewers suggest `Assert.IsType<ServiceRemotingResponseMessageHeader>(result.GetHeader())`, but a previously-addressed finding cited [test.instructions.md](.github/instructions/test.instructions.md) banning `Assert.IsType<T>()` and prescribing the discarded cast. Resolution requires confirming the instruction text and applying repo-wide. Human reviewer should decide.

### ❓ `cancellationToken` field name requires SUT-parameter EOL comment
*Reported by gemini; cross-check gpt Agree, opus Disagree; gemini insisted.*

`csharp.instructions.md` requires `CancellationToken` parameter/field names to be `cancellation`, not `cancellationToken`. The SUT parameter is named `cancellationToken`, so the test field intentionally violates the naming guideline to mirror the SUT, which per `test.instructions.md` may require an EOL comment (e.g. `// SUT parameter name`). Repo-wide grep returned zero matches for such a comment. Human reviewer should decide.
