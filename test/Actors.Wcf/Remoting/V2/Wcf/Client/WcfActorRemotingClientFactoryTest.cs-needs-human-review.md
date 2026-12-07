### ❓ Needs Human Review — Well-known values used in fixture instead of fuzzed/mocked
**Reported by gemini (insists after cross-check); supported by opus; disputed by gpt.**

[gemini]: The fixture uses `readonly Binding clientBinding = null;`, `readonly IServiceRemotingMessageSerializationProvider serializationProvider = null;`, `readonly bool useWrappedMessage = false;`. These should be `Mock.Of<Binding>()`, `Mock.Of<IServiceRemotingMessageSerializationProvider>()`, `fuzzy.Boolean()`. Tests targeting `null`/`false` behaviors should construct their own SUT inline.

[opus cross-check, Agree]: [test.instructions.md](.github/instructions/test.instructions.md#L74-L76) shows `Mock.Of<T>()` for dependency interfaces and `fuzzy.X()` for value types. "Avoid hard-coded test inputs and use Fuzzy to generate them instead." The fixture already follows the pattern for `callbackClient = Mock.Of<...>()`, `servicePartitionResolver = Mock.Of<...>()`, `traceId = fuzzy.String()`. The three flagged fields are out of step. `Binding` is abstract so `Mock.Of<Binding>()` is valid. Tests targeting null/default branches (e.g. `UsesGivenSerializationProvider`, `AppendsFabricActorExceptionConvertorWhenExceptionConvertorsIsNull`) already construct their own SUT inline.

[gpt cross-check, Disagree]: The "strongest tests for dependency calls" rule is about Moq Setup/Verify usage, not a blanket ban on null/default values in fixtures. `serializationProvider = null` and `useWrappedMessage = false` are directly relevant to constructor branches under test — replacing them with mocks would stop the fixture from exercising the default provider path.

[gemini after cross-check, Insist]: Opus correctly applies the guidelines. Relying on `null`/`false` in a shared fixture implicitly couples all tests to the default initialization branches. Tests specifically targeting `null`/`false` behavior should construct the SUT inline.

**Human reviewer should decide**: whether the fixture should switch to mocked/fuzzed defaults with the `null`-branch tests inlining their own SUT (gemini/opus position), or whether keeping `null`/`false` in the fixture is acceptable because they coincide with branches already tested (gpt position).
