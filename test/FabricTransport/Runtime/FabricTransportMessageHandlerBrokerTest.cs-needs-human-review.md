#### ❓ Private-member access — message-identity assertions deviate from inspector guidance and the sibling pattern

**Author (opus):** At [FabricTransportMessageHandlerBrokerTest.cs#L80](test/FabricTransport/Runtime/FabricTransportMessageHandlerBrokerTest.cs#L80) and [FabricTransportMessageHandlerBrokerTest.cs#L160](test/FabricTransport/Runtime/FabricTransportMessageHandlerBrokerTest.cs#L160), the tests assert:

```csharp
Assert.Same(message.Object, actualMessage.Field<NativeFabricTransport.IFabricTransportMessage>().Value);
```

This reaches into the private `nativeInterfaceRoot` field of `FabricTransportMessage` ([FabricTransportMessage.cs#L22](src/FabricTransport/FabricTransportMessage.cs#L22)), which is set by the `ToFabricTransportMessage` callee ([NativeFabricTransportMessage.cs#L34-L62](src/FabricTransport/NativeFabricTransportMessage.cs#L34-L62)), not by the broker SUT. `inspector.instructions.md`: *"Don't access private members when alternatives exist ... Accessing private members in tests indicates a testability issue with the SUT API."* An established alternative exists in the sibling broker test ([FabricTransportCallbackHandlerBrokerTest.cs](test/FabricTransport/Client/FabricTransportCallbackHandlerBrokerTest.cs)), which verifies forwarding using only `GetHeaderAndBodyBuffer(...)` (`Times.Once`) plus the forward `Verify`, with no private-field access. The `BeginProcessRequest`/`HandleOneWay` tests already have both verifications. This does **not** contradict commit `4bca6ae` (which added the `GetHeaderAndBodyBuffer` verification and said nothing about retaining the private-field assertion).

*Why `❓` and not `⚠️`:* the private-field assertion adds one thing the sibling pattern omits — it links the *converted* message to the *forwarded* message (proving the SUT forwards the conversion result of *this* native message rather than some other instance). `FabricTransportMessage` exposes no public accessor for that link, so the choice is between (a) following the inspector rule + sibling pattern by deleting the line, accepting slightly weaker linkage, or (b) keeping the white-box access for stronger coverage. A human should pick. Suggested change if (a): delete the single `Assert.Same(message.Object, ...Field<...>().Value)` line in both `BeginProcessRequest` and `HandleOneWay`; the surrounding `GetHeaderAndBodyBuffer` and forwarding `Verify` calls remain.

**Cross-check — gemini: `Agree`.** The Inspector guidance says not to access private members when alternatives exist. The tests already verify the native message was read via `GetHeaderAndBodyBuffer` and that the service method was called once, matching the sibling pattern; the private-field assertion is redundant. Commit `4bca6ae16b` added the `GetHeaderAndBodyBuffer` verification for conversion coverage and did not describe the private-field assertion as required, so removing only that assertion does not contradict it.

**Cross-check — gpt: `Agree`.** The test already verifies `GetHeaderAndBodyBuffer` is invoked once on the mocked native message and that the service is called with the wrapping `FabricTransportMessage`, sufficient to prove correct translation and forwarding, matching the sibling pattern. The private-field assertion is redundant and violates the `inspector` guidance.

*(No double-check round: both cross-checkers agreed, so the author''s `❓` severity is retained. Both other models would remove the assertion; the residual uncertainty is solely the coverage trade-off the author flagged for a human.)*

**Human decision:** _pending_
