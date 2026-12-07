### ❓ Duplication — `Create` and `CreateUsingCRCId` nested classes repeat ~11 of 13 tests verbatim *(opus)*

**Original finding (opus):** [test/Actors/Remoting/Description/ActorInterfaceDescriptionTest.cs](test/Actors/Remoting/Description/ActorInterfaceDescriptionTest.cs#L30-L196) defines `Create` and `CreateUsingCRCId` as parallel nested classes. Every test other than the four `Id`/`V1Id` assertions ([L34-L36](test/Actors/Remoting/Description/ActorInterfaceDescriptionTest.cs#L34-L36), [L38-L40](test/Actors/Remoting/Description/ActorInterfaceDescriptionTest.cs#L38-L40), [L42-L44](test/Actors/Remoting/Description/ActorInterfaceDescriptionTest.cs#L42-L44), [L50-L52](test/Actors/Remoting/Description/ActorInterfaceDescriptionTest.cs#L50-L52) vs. CRC counterparts at [L123-L125](test/Actors/Remoting/Description/ActorInterfaceDescriptionTest.cs#L123-L125), [L127-L129](test/Actors/Remoting/Description/ActorInterfaceDescriptionTest.cs#L127-L129), [L131-L133](test/Actors/Remoting/Description/ActorInterfaceDescriptionTest.cs#L131-L133), [L139-L141](test/Actors/Remoting/Description/ActorInterfaceDescriptionTest.cs#L139-L141)) is byte-for-byte identical. A bug introduced in either nested class is not caught in the other. Per [test.instructions.md](.github/instructions/test.instructions.md): *"Reduce duplication by extracting code into the constructors of the test classes."* All duplicated tests use only `sut`, `actorInterfaceType`, `create`, and helpers already on the base class. Original proposal: promote shared `[Fact]` methods to the abstract base.

**Cross-check — gemini:** Agree. Confirmed 11 of 13 facts are identical; sharing via the abstract base is idiomatic xUnit.

**Cross-check — gpt:** Agreed on the duplication issue; disagreed with the remedy: [test.instructions.md](.github/instructions/test.instructions.md#L139) says *"Make the base class `abstract` to communicate that it has no test methods of its own,"* which would conflict with putting `[Fact]` methods on `ActorInterfaceDescriptionTest`. Suggested extracting shared helpers below the tests or using another pattern that preserves the nested test classes. Also noted the null-arg explicit-test bodies actually differ between the two classes.

**Opus response — Insist (with revised remedy):** Substantive duplication is real and both reviewers agreed. Adjust the remedy: introduce an intermediate `abstract` nested class (e.g. `Common`) hosting the shared `[Fact]` methods; `Create` and `CreateUsingCRCId` inherit from it instead of from `ActorInterfaceDescriptionTest` directly. Each leaf stays `public sealed` and adds only its own `Id`/`V1Id` facts. The abstract intermediary still communicates "no tests of its own" while a sealed leaf inherits them — preserving both rules.

### ❓ Field grouping — `create` is mixed with SUT parameter fields without separation *(opus)*

**Original finding (opus):** [test/Actors/Remoting/Description/ActorInterfaceDescriptionTest.cs](test/Actors/Remoting/Description/ActorInterfaceDescriptionTest.cs#L18-L23):

```csharp
readonly ActorInterfaceDescription sut;

// Constructor parameters
readonly Type actorInterfaceType = typeof(IValidActor);

readonly Func<Type, ActorInterfaceDescription> create;
```

`create` is not a SUT constructor parameter — it's a test-fixture parameter selecting which factory to invoke. Even with the blank line separator present, suggested adding a separator comment or reordering.

**Cross-check — gemini:** Agree. `create` is a testing-fixture mechanism, not a SUT ctor parameter; even with the blank line its position feels ambiguous.

**Cross-check — gpt:** Disagree. The current layout follows the rule: `sut` first, ctor-parameter field under `// Constructor parameters`, blank line separates `create` below. `create` is not inside the ctor-parameter block. Adding a separator comment is taste, not a rule violation.

**Opus response — Insist (with corrected justification):** GPT's defense rests on an incorrect reading. The base constructor is `ActorInterfaceDescriptionTest(Func<Type, ActorInterfaceDescription> create)` — the **only** constructor parameter is `create`. `actorInterfaceType` is **not** a constructor parameter; it's a fixture field. The current layout therefore mislabels `actorInterfaceType` as "Constructor parameters" while the actual constructor parameter (`create`) sits below the separator as if it were unrelated fixture state. Per [test.instructions.md](.github/instructions/test.instructions.md#L156-L160), the correct layout is:

```csharp
readonly ActorInterfaceDescription sut;

// Constructor parameters
readonly Func<Type, ActorInterfaceDescription> create;

readonly Type actorInterfaceType = typeof(IValidActor);
```

The original framing was imprecise; the underlying issue is mislabeling of which field is the constructor parameter.
