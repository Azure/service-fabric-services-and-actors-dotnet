#### ❓ Needs Human Review — Three pairs of tests on the `remotingRequestMessage == null` exception branch (reported by opus; gpt agreed, gemini disagreed; opus insisted)

**Author (opus):** The catch block in [FabricTransportMessageHandler.cs#L82-L99](src/Services.Remoting/V2/FabricTransport/Runtime/FabricTransportMessageHandler.cs#L82) branches only between two `ServiceTrace.Source.WriteWarning(...)` calls; both branches converge on `CreateFabricTransportExceptionMessage(ex)` and the same `finally { Dispose(); OnRequestResponseEnd(); }`. The trace text is not asserted by any test.

The file pairs three tests on each branch:
- `ReturnsMessageWithHasRemoteExceptionHeaderWhenRemotingMessageHandlerThrows` ↔ `...WhenRequestMessageCreationThrows`
- `ReturnsMessageWithSerializedExceptionBodyWhenRemotingMessageHandlerThrows` ↔ `...WhenRequestMessageCreationThrows`
- `DisposesInputMessageWhenRemotingMessageHandlerThrows` ↔ `...WhenRequestMessageCreationThrows`

Action: collapse the three `*WhenRequestMessageCreationThrows` tests into a single test that proves the catch block tolerates a null `remotingRequestMessage` (the body, header, and dispose paths are already covered by the sibling-branch tests).

**Cross-check — gpt: Agree.** Both production paths converge on the same exception-message construction and `finally` block; the three duplicate tests cover already-covered behavior. Collapse into one null-branch test.

**Cross-check — gemini: Disagree.** The pairs CAN fail independently: sabotaging `header.AddHeader("HasRemoteException", ...)` fails the *HasRemoteExceptionHeader* tests while leaving body/dispose passing. The catch block has an explicit `if (remotingRequestMessage != null)` for telemetry, requiring both branches for 100% branch coverage; the three assertions test distinct logical aspects.

**Author response — opus: Insist.** "Both reviewers focus on the wrong axis. The pairs to collapse are the *null vs non-null `remotingRequestMessage`* variants of the **same** assertion (header, body, dispose) — not the three different assertions themselves. gemini's argument justifies keeping the three different assertions (which my recommendation already preserves) — it does not justify keeping both the `*WhenRemotingMessageHandlerThrows` and `*WhenRequestMessageCreationThrows` variants of each. The only branch between the two paths is the `WriteWarning` telemetry message text, which none of the six tests assert."

Human reviewer should confirm whether the dual variants are intentional branch coverage of the `if (remotingRequestMessage != null)` telemetry fork or a redundant duplication.

#### ❓ Needs Human Review — Merge `Emits*DiagnosticEvents` into one test (gemini ⚠️ insists; gpt Agree, opus Disagree)

Original finding (gemini): `EmitsRequestResponseDiagnosticEvents`, `EmitsCreateTransportMessageDiagnosticEvents`, and `EmitsRemotingRequestDiagnosticEvents` execute the same SUT act-phase. Merge into a single `EmitsAllDiagnosticEvents` test.

- gpt: **Agree.** "The three diagnostic tests run the same default `RequestResponseAsync` success path and only split assertions by event family. The SUT emits those events sequentially in one path. The test guidance says one test may have multiple assertions for the same aspect and not to split sequential product code (`test.instructions.md` L247-L250)."
- opus: **Disagree.** "Per `test.instructions.md`: 'Each test method should verify a single logical aspect of a single member of the SUT' and 'Create a separate test for each logical branch in the product code.' The three tests verify three distinct groups of diagnostic events. Sharing the same act-phase is normal — many tests in this file share the same act-phase too. Merging would violate the single-aspect guideline."

gemini's response after cross-check: **Insist.** "The instructions clarify that sequential side-effects on the same branch should be collapsed into shared assertions within a single test. Opus's framing as 'separate logical aspects' misapplies the rule."

A human reviewer should decide whether the three diagnostic event families constitute one logical aspect (sequential side-effects on the success path) or three (distinct event categories with distinct timestamps).
