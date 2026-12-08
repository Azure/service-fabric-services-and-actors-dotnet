### ❓ Needs Human Review — Local `var sut` / `new readonly sut` shadowing the base `sut`

Reported by **Gemini**; cross-check split (**Opus Agree**, **GPT Disagree**); author **Insists**.

The base class initializes `sut = new ExceptionSerializer(convertors, settings)` with `convertors = []` ([test/Services.Remoting/ExceptionSerializerTest.cs#L24-L35](test/Services.Remoting/ExceptionSerializerTest.cs#L24)), but every consuming nested test creates its own local `sut` (L104, L115, L136, L156, L169) or shadows it with `new readonly` (L182). The base `sut` is assigned but never read.

- **Author (Gemini) — Insist:** The empty-convertor base arrangement makes `sut` unusable for any `BuildRemoteException` test, defeating the central-`sut` pattern. The `TraceTest` exemplar in `test.instructions.md` shows the base `sut` should be constructed with mocked dependencies that nested classes interact with. Recommended fix: inject `Mock<IExceptionConvertor>` (or a mutable list of mocked convertors) and `Mock<IExceptionSerializerSettings>` into the base parameter fields so nested tests can arrange behavior on the shared `sut`.
- **Opus (Agree):** Same reasoning — base `sut` with empty `convertors` is degenerate; reviewer's fix matches the exemplar.
- **GPT (Disagree):** The cited rules say to create and initialize a base `sut` but do not require every test to use it. Local `sut` instances at L136, L156, L169 arrange method-specific convertor/settings dependencies — that's a legitimate variation. Confirmed no live IDE0052 diagnostic for this file.

A human reviewer should decide whether the restructuring (injecting mocks into the base arrangement) is in scope for this PR, given the explicit out-of-scope constraint on SUT changes. Note the restructuring is purely test-side and does not modify the SUT.

### ❓ Needs Human Review — `SerializeRemoteException(Exception)` branch coverage

Reported by: **gemini** (⚠️). Cross-check: **gpt: Agree**, **opus: Disagree**. Author response: **Insist**.

**Gemini''s original finding:** `SerializeRemoteException(Exception)` invokes `BuildRemoteException` whose branches include depth/breadth truncation and convertor fallback. Per [test.instructions.md](.github/instructions/test.instructions.md): "Test every branch of the target, including branches in other SUT members it invokes. Other SUT members called by the target are part of the target''s implementation… tests must cover every branch its SUT callees take, even when those branches also surface in the callees'' own tests." Current `SerializeRemoteException` nested class has only one happy-path test.

**gpt (Agree):** The rule is unusually explicit; the wrapper''s only test is happy-path serialization round-trip, so the callee branches are not exercised through the target.

**opus (Disagree):** `SerializeRemoteException(Exception)` is a 2-line passthrough with zero branches of its own. Duplicating `BuildRemoteException` truncation/fallback tests would test the same logic twice; the existing test covering the round-trip into `RemoteException2` is sufficient.

**Gemini''s response (Insist):** The instruction explicitly mandates covering callee branches regardless of duplication. opus''s invocation of "Don''t separate tests for sequential product code" and "Minimize cross-member dependencies in assertions" misapplies those rules — the former addresses straight-line code, the latter assertion helpers.

**Human reviewer should decide** whether the literal reading of the branch-coverage rule applies to a true passthrough wrapper, or whether the round-trip test already adequately covers the wrapper''s contract.
### ❓ Needs Human Review — Local `settings` shadowing base field in `CreateDefault.UsesPassedSettings`

Reported by: **Opus** 💡. Cross-check: **GPT Agree**, **Gemini Disagree**. **Opus Insists** after cross-check.

**Opus original:** `var settings = Mock.Of<IExceptionSerializerSettings>(...)` shadows the base `settings` field. Lift to a `// Method parameters` field on the `CreateDefault` nested class (using `new readonly IExceptionSerializerSettings settings = ...`) to match the convention already applied to `exceptionConvertors`.

**Gemini disagreement:** Test legitimately needs a custom `RemotingExceptionDepth = 1`; lifting it would affect sibling tests inappropriately; other tests in the file deliberately shadow this field (e.g., `TruncatesInnerExceptionChainAtRemotingExceptionDepth`).

**GPT agreement:** test.instructions.md (lines 109, 149-152) prescribes "Method parameters" fields on nested test classes mirroring the SUT method''s parameters. `CreateDefault(exceptionConvertors, settings)` has two parameters; only one is lifted.

**Opus insistence:** The three other tests in `CreateDefault` either don''t depend on specific setting values or pass `null` explicitly, so a depth-1 mock at class scope would not break them. Gemini''s "sibling tests also shadow" point reinforces, not refutes, the anti-pattern.

Human reviewer should decide whether the test.instructions.md "Method parameters" convention applies when the value is test-specific.