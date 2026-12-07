### ❓ Missing argument validation — author insists (gemini)

**Original finding (gemini ⚠️):** Per [test.instructions.md](.github/instructions/test.instructions.md), missing argument validation is a SUT bug and must be covered by explicit tests. The SUT methods do not validate references:
- `HandleOneWayMessage` dereferences `requestMessage.GetHeader()` without a null check.
- `RegisterSubscriber` / `TryUnregisterSubscriber` flow through `GetAndEnsureEventId` → `IdUtil.ComputeIdWithCRC(eventInterfaceType)` which dereferences `type.Name`.

**gpt cross-check (Disagree):** `IdUtil.ComputeIdWithCRC(null)` throws `NullReferenceException`, not `ArgumentNullException`. Tests that expect `NullReferenceException` would codify the bug. Correct tests would expect `ArgumentNullException`, which requires a SUT fix — explicitly out of scope.

**opus cross-check (Agree):** Cites test.instructions.md L392 — scope excludes SUT fix but not the tests.

**Author response (gemini, Insist):** The repo guidance covers exactly this case: add tests expecting `ArgumentNullException`, mark them `[Fact(Explicit = true)] // TODO: SUT bug. Missing argument validation`, and do not fix the SUT bug. This documents the bug without violating the user's scope restriction.

Human reviewer: please confirm whether explicit-skipped tests documenting the missing validation should be added now, or deferred to a follow-up dedicated to SUT fixes.

### ❓ Needs Human Review — Private-field seeding in `DoesNothingWhenInterfaceIdHasNoRegisteredDispatcher` (opus; gpt agreed; gemini disagreed; opus insisted)

[test/Actors/Remoting/V2/Client/ActorEventSubscriberManagerTest.cs](test/Actors/Remoting/V2/Client/ActorEventSubscriberManagerTest.cs#L65-L80)

**Opus''s original finding:** The test writes directly into the private `subscriptionIdToInfoMap` dictionary via `sut.Field<ConcurrentDictionary<Guid, SubscriptionInfo>>().Value[...] = ...`. Per [inspector.instructions.md](.github/instructions/inspector.instructions.md): "Don''t access private members when alternatives exist." `HandleOneWayMessage` checks `eventIdToDispatchersMap.TryGetValue(actorHeaders.InterfaceId, ...)` first and returns immediately, so the injected `SubscriptionInfo` is never read on this code path. Equivalent black-box arrangement: set `headers.Object.InterfaceId = IdUtil.ComputeIdWithCRC(typeof(IEventB))` (unregistered) and call `HandleOneWayMessage`.

**Gpt cross-check (Agree):** Inspector rules allow private access only when no public/internal arrangement exists. Setting the header `InterfaceId` to `IEventB` would exercise the same early return through public behavior.

**Gemini cross-check (Disagree):** The proposed black-box alternative does not independently test the guard it targets. `HandleOneWayMessage` has three consecutive guards; if guard #1 were removed, guard #2 would still reject the unregistered `SubscriptionId`. The Inspector seeding is the author''s deliberate way to isolate the first branch.

**Opus insists, with refined analysis:** Gemini''s mutation argument doesn''t hold because the dispatch call is wrapped in a `try { ... } catch { /* ignored */ }`. If guard #1 is deleted in the seeded test, `eventDispatcher` becomes `null`, the remaining guards pass (the seeded `eventBInfo` routes correctly and `eventBId == InterfaceId`), `eventDispatcher.Dispatch(...)` throws `NullReferenceException`, the catch swallows it, and `dispatcher.OnDispatchCount` stays 0 — the mutant survives in both arrangements. Because the seeding does not deliver the independent guard coverage the inline comment claims, the instructions'' "don''t access private members when alternatives exist" applies. Drop the field write and use `headers.Object.InterfaceId = IdUtil.ComputeIdWithCRC(typeof(IEventB))`.

Human reviewer should adjudicate: confirm the `catch`-all behavior, decide whether the seeded test provides any signal that the black-box alternative does not, and choose to keep, simplify, or remove the private-field arrangement.

### ❓ Needs Human Review — Cross-member dependency on `IdUtil.ComputeIdWithCRC` in `RegisterSubscriber.ReturnsActiveSubscriptionInfoWithSubscriberMatchingArguments` (opus; gpt agreed; gemini disagreed; opus insisted)

[test/Actors/Remoting/V2/Client/ActorEventSubscriberManagerTest.cs](test/Actors/Remoting/V2/Client/ActorEventSubscriberManagerTest.cs#L156-L163)

**opus''s finding:** The assertion calls `IdUtil.ComputeIdWithCRC(eventInterfaceType)` to compute the expected `Subscriber.EventId`. The SUT also computes the event id via the same call ([src/Actors/Remoting/V2/Client/ActorEventSubscriberManager.cs](src/Actors/Remoting/V2/Client/ActorEventSubscriberManager.cs#L74-L80)). Per [.github/instructions/test.instructions.md](.github/instructions/test.instructions.md#L399-L403) ("Minimize cross-member dependencies in assertions"), a defect in `ComputeIdWithCRC` would mirror on both sides and the test would silently pass. Pre-compute the expected id once as a literal constant or a documented test-class field.

**gpt cross-check (Agree):** Rule exists verbatim at the cited line; a fixed expected event id breaks the symmetry.

**gemini cross-check (Disagree):** Disputed the rule''s existence (incorrect — rule is present at L399-L403). On the merits: using a deterministic pure utility is acceptable; `IdUtil` defects should be caught by `IdUtilTest`.

**opus insists, refined:** The rule exists as cited; the symmetric-defect argument applies — when the same computation appears on both sides, a bug produces matching wrong values and the test passes silently. Practical risk is low because `IdUtil.ComputeIdWithCRC` is a deterministic pure function in the same assembly with its own tests; this is `💡`-grade, not a blocker.

**For human reviewer:** confirm whether the project''s "minimize cross-member dependencies" rule is intended to apply to deterministic pure utilities like `IdUtil.ComputeIdWithCRC`, and decide whether to substitute a literal expected id for tighter coupling-isolation.

### ❓ Needs Human Review — File header does not match `file_header_template` (gpt ⚠️ Insist; gemini Agree; opus Disagree)

[ActorEventSubscriberManagerTest.cs](test/Actors/Remoting/V2/Client/ActorEventSubscriberManagerTest.cs#L1-L4) uses the four-line banner header, but [.editorconfig](.editorconfig#L28) defines `file_header_template` as the two content lines only, and [.editorconfig](.editorconfig#L89) sets `IDE0073` to warning. [csharp.instructions.md](.github/instructions/csharp.instructions.md#L7) explicitly notes legacy headers may differ from the configured template.

**gpt (original):** Change to the two-line template:

```csharp
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
```

**gemini (cross-check, Agree):** `.editorconfig` is strict; Roslyn analyzers will emit a diagnostic when the header does not match the template text.

**opus (cross-check, Disagree):** The four-line banner is the universal convention in this repo — every other `.cs` file sampled, including all ~30 newly added `.cs` files in this same branch (e.g., `ActorCodeBuilderTest.cs`, `BasicDataContractActorHeaderSerializerTest.cs`, `TestAssembly.cs`, `SubscriberTest.cs`), uses the identical banner. Per [coding.instructions.md](.github/instructions/coding.instructions.md), style rules apply to new code, but singling out one file in a PR where every sibling new file uses the same header creates inconsistency rather than fixing it. If `IDE0073` is genuinely firing, the right fix is repo-wide (either update `file_header_template` or update all files), not a one-file change.

**gpt (response to cross-check, Insist):** The configured template and current diagnostics are stronger evidence than sampled legacy convention. Adjustment: scope the recommendation broadly — "new/modified C# files should use the configured two-line header, or the PR should deliberately update `.editorconfig`" — rather than implying this one file is uniquely wrong.

**For human reviewer:** Decide whether to (a) keep the banner and update `.editorconfig` to include it, (b) strip the banner from all new files in this PR to match `file_header_template`, or (c) defer to a follow-up cleanup PR.
