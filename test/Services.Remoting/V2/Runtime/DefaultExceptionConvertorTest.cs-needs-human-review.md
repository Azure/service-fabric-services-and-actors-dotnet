### ❓ Needs Human Review — `ReturnsTrueAndBuildsServiceExceptionFromOriginalException` mixes branch coverage and arrangement assertion

Reported by: opus. Cross-check: gpt **Agree**; gemini **Disagree** with splitting (cited "Don''t separate tests for sequential product code"), **Agree** with removing the arrangement assertion. Opus re-evaluation: **Retracted** the 5-way split, **Insists** on two narrower points:

1. The negative `Assert.False(serviceException.ActualExceptionData.ContainsKey("FabricErrorCode"))` is not sequential code — it asserts the non-`FabricException` branch of the SUT''s conditional. Per [test.instructions.md](.github/instructions/test.instructions.md) ("Create a separate test for each logical branch in the product code"), that assertion belongs in its own test, or merged with the existing `IncludesFabricErrorCodeInActualExceptionDataWhenOriginalExceptionIsFabricException` test that asserts the positive case.
2. `Assert.NotNull(originalException.StackTrace)` ([line 56](test/Services.Remoting/V2/Runtime/DefaultExceptionConvertorTest.cs#L56)) asserts on test arrangement (the `Throw<T>` helper-produced stack trace), not SUT behavior. All three models agreed it should be removed or relocated into the helper as a fixture precondition.

Human reviewer should decide whether the branch assertion warrants extraction and how to handle the arrangement assertion.

### ❓ Needs Human Review — Inconsistent key references (`nameof` vs literal)

Reported by: opus. Cross-check: gpt **Disagree** with literal-symmetry option, suggested `const string FabricErrorCodeKey = nameof(FabricErrorCode)`. gemini **Disagree** with literal-symmetry option, suggested upgrading `"FabricErrorCode"` to `nameof(FabricErrorCode)`. Opus re-evaluation: **Retracted** in favor of option (a) — both should be string literals matching the SUT''s wire contract.

[Line 59](test/Services.Remoting/V2/Runtime/DefaultExceptionConvertorTest.cs#L59) uses `nameof(Exception.HResult)`; [line 69](test/Services.Remoting/V2/Runtime/DefaultExceptionConvertorTest.cs#L69) hard-codes `"FabricErrorCode"`. The SUT (`FabricExceptionKnownTypes.cs:333-334`) writes both keys as bare string literals. Opus argues `nameof(Exception.HResult)` is a coincidence-driven antipattern — renaming `Exception.HResult` or the `FabricErrorCode` enum would silently change the test''s expected key without changing the SUT''s actual wire-format key, masking a real break. The two cross-checkers prioritize the [csharp.instructions.md](.github/instructions/csharp.instructions.md) rule preferring `nameof(...)` over hard-coded type/member-name string literals.

Human reviewer should decide whether these strings are "type/member names" (favor `nameof`) or "wire-format keys" (favor string literals decoupled from member names).
