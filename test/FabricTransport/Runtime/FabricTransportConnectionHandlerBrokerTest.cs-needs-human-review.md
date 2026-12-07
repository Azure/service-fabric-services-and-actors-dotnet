#### [❓](# "Needs Human Review") Test Scope — `InvokesCallbackWithReturnedContextWhenTaskCompletes` mostly tests the `Utility` callee, not the SUT

**Reported by:** opus (gemini and gpt did not report independently; both **Agree** on cross-check)

In both `BeginProcessConnect` and `BeginProcessDisconnect`, the `InvokesCallbackWithReturnedContextWhenTaskCompletes` tests assert three things — the callback is *not* invoked before the wrapped task completes, that it *is* invoked exactly once afterward, and that it receives the same context the SUT returned:

```csharp
Assert.False(callbackInvoked.Task.IsCompleted);
...
Assert.Same(returnedContext, await callbackInvoked.Task);
Mock.Get(callback).Verify(_ => _.Invoke(It.IsAny<IFabricAsyncOperationContext>()), Times.Once);
```

All three are properties of `Utility.WrapNativeAsyncMethodImplementation`''s deferred-dispatch contract, which lives in `System.Fabric.Interop.Utility` (Service Fabric runtime, outside this repo) — the SUT contains no code that invokes the callback or pairs it with the returned context. Per test.instructions.md "*Don''t test the behavior of the target''s callees, only that they are called*." The sibling FabricTransportMessageHandlerBrokerTest.cs — the established pattern referenced by prior commits — deliberately omits any deferred-callback test, verifying only argument forwarding and a non-null returned context.

**Author''s reason for flagging rather than asserting a change (opus):** the test does cover one thin genuine SUT behavior — that the `callback` parameter is forwarded to `Utility` at all (no other test exercises the `callback` argument), and `Utility` is a static early-bound call that can''t be mocked, so an integration-style test is the only way to observe forwarding. A reviewer could reasonably (a) keep these as intentional integration tests, (b) trim them to assert only callback forwarding, or (c) remove them to match the sibling and accept the same forwarding-coverage gap. No prior commit message resolves this specific question, so it is not a contradiction of resolved findings.

**Cross-check — gpt (Agree):** The SUT''s `BeginProcess*` only construct managed arguments and pass the callback into `Utility.WrapNativeAsyncMethodImplementation`; they contain no callback-invocation logic. The tests assert deferred invocation, exactly-once invocation, and returned-context identity, which are properties of the wrapper/callback adapter contract — conflicting with "Don''t test the behavior of the target''s callees, only that they are called," including early-bound callees. The counterpoint is real (static `Utility` can''t be mocked), but these tests go beyond proving "callback was forwarded" and assert the callee''s deferred-dispatch semantics. The sibling `FabricTransportMessageHandlerBrokerTest` only verifies a non-null returned context and argument forwarding, which is more consistent with the rule.

**Cross-check — gemini (Agree):** The SUT contains no internal logic for callback handling, timing, or context mapping — it forwards to `Utility`. The tests verify deferred execution and ensure no premature callback interaction, which is precisely testing `System.Fabric.Interop.Utility` (the callee). While an integration test is the only way to ensure the static `Utility` receives the `callback`, the guidelines instruct accepting that coverage loss; this matches the `FabricTransportMessageHandlerBrokerTest.BeginProcessRequest` precedent which solely verifies returned context and argument mapping.

**What a human should focus on:** decide whether forwarding the `callback` argument warrants an integration test that necessarily exercises `Utility`''s dispatch contract, or whether consistency with the sibling and the callee-testing rule should win.

**Human decision:** _pending_
