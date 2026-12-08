#### ❓ Style — `GetReceivedBuffer` test name does not refer to the SUT parameter by name (opus, gpt; gemini agreed via cross-check)

`test.instructions.md` says "Refer to a SUT parameter by its name." [IncomingMessageBodyTest.cs](test/Services.Remoting/V2/Messaging/IncomingMessageBodyTest.cs#L54) names the test `ReturnsStreamPassedToConstructor`. The constructor parameter is `receivedBufferStream`, so `ReturnsReceivedBufferStreamPassedToConstructor` matches the convention more precisely.

- **opus** (original 💡, no change required): rule applies but minor; consistent with conversational style elsewhere.
- **gpt** (cross-check Agree): finding is real and the suggested rename aligns better; treats as nit, not blocking.
- **gemini** (cross-check Disagree with opus's "no change required"): rule is mandatory with no single-parameter carve-out; rename required.
- **opus** (re-evaluation: Insist, change required): the "no change required" softening was unwarranted; `stream` is not the parameter name. Recommends `ReturnsReceivedBufferStreamPassedToConstructor`.

Human reviewer should decide whether the convention applies strictly here or whether `GetReceivedBuffer`'s containing class name already provides sufficient context.
