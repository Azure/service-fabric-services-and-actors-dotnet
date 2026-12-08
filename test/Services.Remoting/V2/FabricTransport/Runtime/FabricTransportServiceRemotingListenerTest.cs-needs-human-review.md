#### ❓ `CloseAsync` ordering — await before `Dispose()` not verified — reported by `opus` (Insist); `gpt` agreed, `gemini` disagreed

**Original (opus):** SUT does `await fabricTransportlistener.CloseAsync(cancellationToken); this.Dispose();`. Two existing tests verify each step independently but not ordering; inverting the SUT order would still pass.

**gpt — Agree.** Inverting would call `CloseAsync` on a disposed listener (real production failure); covering as one observable behavior aligns with the rule against splitting sequential product code.

**gemini — Disagree.** Validating chronological order of flat sequential code is over-specification; cites *"Don't separate tests for sequential product code... single test with two assertions"* and *"Don't create tests for consistency or structural symmetry."*

**opus re-evaluation — Insist.** Ordering here is a real behavioral contract (calling `CloseAsync` on a disposed listener is observable failure), not structural symmetry. The two existing tests are themselves over-separated and should be merged into one `CloseAsync` test that asserts (a) the token was forwarded, (b) dependencies were disposed, and (c) `CloseAsync` completed before `Dispose` was invoked — using a `Callback` (not `MockSequence`) to record ordering without brittleness.

A human reviewer should decide whether the ordering assertion adds value commensurate with the brittleness it introduces, and whether the two `CloseAsync` tests should be merged.

#### ❓ Discard for `Assert.ThrowsAsync` return value (gpt — Insist; gemini agrees, opus disagrees)

**gpt (original):** At [test/Services.Remoting/V2/FabricTransport/Runtime/FabricTransportServiceRemotingListenerTest.cs#L133](test/Services.Remoting/V2/FabricTransport/Runtime/FabricTransportServiceRemotingListenerTest.cs#L133): `await Assert.ThrowsAsync<TaskCanceledException>(() => sut.OpenAsync(cts.Token));` — return value (exception) is unused. Editor reports IDE0058 "Expression value is never used". Change to `_ = await Assert.ThrowsAsync<TaskCanceledException>(...)` per the discard guidance.

**gemini cross-check — Agree.** Explicit discard conforms to `.editorconfig` `csharp_style_unused_value_expression_statement_preference = discard_variable:warning` and avoids the IDE0058 warning.

**opus cross-check — Disagree.** `.editorconfig` sets it as `:warning`, not error. 10+ existing matches across the repo use the same pattern without `_ =`. Recent successful builds did not surface the warning. Current code matches the dominant repo convention.

**gpt re-evaluation — Insist (with narrowed severity).** Editor reports IDE0058 on L133 and `.editorconfig` explicitly prefers `discard_variable`. However, this is a style finding only, not a correctness issue. gpt found only 3 unwrapped `await Assert.ThrowsAsync<...>` expression statements (not "10+" as opus claimed) and no existing `_ = await Assert.ThrowsAsync<...>` matches. Recommendation: make new/changed code warning-clean per repo's configured analyzer preference, but don't treat as blocking.

**For human review:** Decide whether to (a) apply `_ =` here to silence IDE0058, (b) leave as-is to match the partial existing convention, or (c) standardize one way across the repo. The discrepancy on the count of existing usages (3 vs 10+) should be verified before deciding.
