#### ❓ Moq pattern — Add `Verify(_ => _.CreateInstance(), Times.Once)` to `ReturnsInitializedActorProxy`

Reported by Opus (💡). Cross-check: GPT Agree, Gemini Disagree. Opus Insist after cross-check.

Opus / GPT position: [moq.instructions.md](.github/instructions/moq.instructions.md) prescribes pairing `Assert.Same(expected, actual)` with `dep.Verify(..., Times.Once)` for non-void dependency calls. Without `Verify`, an extra `CreateInstance()` invocation would not be detected because `Returns(expected)` returns the same instance every time. The sibling test [ActorEventProxyGeneratorTest.cs](test/Actors/Remoting/V2/Builder/ActorEventProxyGeneratorTest.cs#L47-L55) already follows this exact pattern. Suggested:

```csharp
proxyActivator.Verify(_ => _.CreateInstance(), Times.Once);
```

Gemini position: The `It.IsAny()` guidance in moq.instructions.md addresses unexpected-argument calls; `CreateInstance()` is parameterless, so that risk doesn''t apply.

Opus rebuttal: Gemini reads `It.IsAny()` guidance too narrowly — it concerns *which arguments* to use in `Verify`, not whether `Verify(Times.Once)` is required. For a parameterless method, `Assert.Same` alone doesn''t rule out duplicate invocations.

#### ❓ Test organization — Move `ProxyInterfaceType` initialization assertion into `Constructor` test class

Reported by Opus (💡, "acceptable as-is"). Cross-check: GPT Disagree-with-conclusion (agrees the assertion should move), Gemini Disagree (claimed rule doesn''t exist). Opus Insist after cross-check.

Opus / GPT position: [test.instructions.md](.github/instructions/test.instructions.md#L344) states *"Test member initialization in the constructor test, not the member tests. Initialization is a logical aspect of the constructor(s)."* The `Constructor` nested class already exists at [ActorProxyGeneratorTest.cs](test/Actors/Remoting/V2/Builder/ActorProxyGeneratorTest.cs#L33-L52), so moving `ReturnsValueInitializedByConstructor` ([L102-L106](test/Actors/Remoting/V2/Builder/ActorProxyGeneratorTest.cs#L102-L106)) there honors the rule without duplicating member tests. Local precedent: [ActorEventProxyGeneratorTest.Constructor.InitializesProxyInterfaceType](test/Actors/Remoting/V2/Builder/ActorEventProxyGeneratorTest.cs#L28-L32).

Gemini position: The cited rule does not exist in `test.instructions.md` (factually contradicted by GPT''s and Opus''s citations of L344).

Opus rebuttal: Gemini''s claim is factually wrong — the rule is at [test.instructions.md L344](.github/instructions/test.instructions.md#L344). The "two guidelines pull in opposite directions" framing in Opus''s original note isn''t supported because a `Constructor` class already exists, so no new class is created.

