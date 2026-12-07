#### ⚠️ Constructor Validation — Missing tests for null reference arguments
*(Reported by GPT as ⚠️; noted by Opus as 📝 citing the out-of-scope constraint)*

[Subscriber.cs](src/Actors/Client/Subscriber.cs) stores `actorId` and `instance` without null checks; subsequent `Equals`/`GetHashCode` calls dereference them. Per [test.instructions.md](.github/instructions/test.instructions.md), missing argument validation that surfaces as `NullReferenceException` should be covered, and SUT-bug tests should be marked `[Fact(Explicit = true)] // TODO: SUT bug. ...`. Adding such tests is a test-only change and does not modify `Subscriber`, so it remains within the user's stated scope. Pattern reference: [ActorProxyTest.cs](test/Actors/Client/ActorProxyTest.cs).

**Change**: add `ThrowsArgumentNullExceptionWhenActorIdIsNull` and `ThrowsArgumentNullExceptionWhenInstanceIsNull` to the `Constructor` nested class, asserting `ParamName == nameof(actorId)` / `nameof(instance)`, marked `[Fact(Explicit = true)]`.

*Opus's perspective: treats this as 📝 because the user's "testability improvements" wording may extend to deferring documentation of latent SUT defects. Resolution left to the author.*


#### ❓ Needs Human Review — `GetHashCode` coverage for equal-by-value `ActorId` with different reference
*(Reported by GPT as ⚠️; Gemini agreed on cross-check; Opus disagreed; GPT insisted after seeing both perspectives.)*

**GPT''s position (Insist):** `Subscriber.Equals` treats two subscribers as equal when `EventId` values match, `ActorId` values are equal by `ActorId.Equals`, and `Instance` is the same reference — so two `Subscriber` instances with different `ActorId` *references* can still be equal. The current test at [SubscriberTest.cs](test/Actors/Client/SubscriberTest.cs#L93) only proves the narrower case where the `ActorId` reference is identical. A `Subscriber.GetHashCode` mutation that used reference identity for `ActorId` would still pass. This is not about re-testing `ActorId.GetHashCode` — it is about exercising `Subscriber`''s own contract for the full equality relation `Subscriber.Equals` defines.

**Recommended change (per GPT):** extract the existing same-value/different-reference `ActorId` clone helper from the `Equals` test and reuse it so the assertion becomes `new Subscriber(CloneActorId(), eventId, instance).GetHashCode() == sut.GetHashCode()`. One representative cloned `ActorId` matching the existing `Equals` boundary is sufficient.

**Gemini''s cross-check (Agree):** The .NET contract mandates that `Equals`-equal objects produce equal hash codes; the `Equals` test acknowledges this with a cloned `ActorId`; using the same clone in the `GetHashCode` test aligns hash behavior with the value-based equivalence enforced by `Equals`.

**Opus''s cross-check (Disagree):** `Subscriber.GetHashCode()` is a straight delegation to `this.ActorId.GetHashCode()` combined with other fields — there is no Subscriber-level branch where reference identity could be used. Whether equal-by-value `ActorId`s hash equal is a property of `ActorId`, belonging in `ActorIdTest`. [test.instructions.md](.github/instructions/test.instructions.md) directs: *"Don''t test the behavior of SUT''s dependencies (other types), only that they are called."* The existing test already covers Subscriber''s own contract; adding the clone case verifies dependency behavior.

**For the human reviewer:** decide whether the `GetHashCode` test should mirror the `Equals` boundary by using a value-equal but reference-different `ActorId`. The disagreement is whether covering Subscriber''s stated equality contract end-to-end outweighs the rule against re-testing dependency semantics.
