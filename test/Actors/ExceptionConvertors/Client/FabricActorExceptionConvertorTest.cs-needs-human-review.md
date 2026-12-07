### ❓ Avoid `Assert.IsType` *(GPT; cross-check: Opus Agree, Gemini Disagree; author Insists)*

GPT and Opus cite [test.instructions.md#L520](.github/instructions/test.instructions.md#L520): "Don't use `Assert.IsAssignableFrom<T>()` or `Assert.IsType<T>()`. ... To test SUT's inherited APIs, use type casting instead." Three sites in the file use `Assert.IsType`: [#L49](test/Actors/ExceptionConvertors/Client/FabricActorExceptionConvertorTest.cs#L49), [#L77](test/Actors/ExceptionConvertors/Client/FabricActorExceptionConvertorTest.cs#L77), [#L96](test/Actors/ExceptionConvertors/Client/FabricActorExceptionConvertorTest.cs#L96).

GPT's recommendation: replace with `Assert.Equal(knownType, actual.GetType())` at the data-driven site and `Assert.Equal(typeof(DuplicateMessageException), actual.GetType())` (or a cast) at the fixed-type sites.

Gemini disagreed, claiming no such rule exists in the instruction files. GPT re-examined the cited line and insists the rule is present and applies here. **Human reviewer should confirm the rule on line 520 and decide whether to apply it. The reviewer should also evaluate the nuance: these tests verify the *produced runtime type* as part of the SUT's observable behavior, not an inherited API — but the rule as worded is unconditional.**
