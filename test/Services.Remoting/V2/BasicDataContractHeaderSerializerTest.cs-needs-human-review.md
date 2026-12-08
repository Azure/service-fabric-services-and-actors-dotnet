#### ❓ Target Framework Coverage — `BasicDataContractHeaderSerializerTest` is excluded from `net472`

**Reported by:** gpt · **Cross-check:** gemini Agree, opus Agree (appropriate to keep as ❓)

[test/Services.Remoting/Microsoft.ServiceFabric.Services.Remoting.Tests.csproj](test/Services.Remoting/Microsoft.ServiceFabric.Services.Remoting.Tests.csproj#L20-L23) removes all `.cs` files under `'$(TargetFramework)' == 'net472'` and re-includes only `ServiceRemotingProviderAttributeTest.cs` and `AssemblyInfo.cs`. The new test file is therefore not compiled or executed for `net472`.

Empirically verified: a focused multi-target run passes 45 tests across `net8.0`/`net9.0`/`net10.0` (3 explicit skipped); the `net472` target discovers zero matching tests, and an unfiltered `net472` run finds only 4 tests total.

Relevant context:
- SUT [src/Services.Remoting/Microsoft.ServiceFabric.Services.Remoting.csproj](src/Services.Remoting/Microsoft.ServiceFabric.Services.Remoting.csproj#L4) targets `net8.0;net462` (loadable by `net472` consumers).
- [test/Directory.Build.props](test/Directory.Build.props#L4) defines `net472` as a test target.
- [.github/instructions/test.instructions.md](.github/instructions/test.instructions.md#L427) lists "Every `TargetFramework`" under required test-coverage dimensions.

opus notes the carve-out is a pre-existing project-level decision (likely related to xunit.v3 / Microsoft.Testing.Extensions support on .NET Framework or native SF dependencies) inherited by this PR rather than introduced by it. A human should decide whether to add `V2\BasicDataContractHeaderSerializerTest.cs` to the `net472` re-include list or confirm the project intentionally excludes V2 tests from .NET Framework coverage.


### ❓ Needs Human Review — redundant assertions in `Constructor` round-trips

**Reported by:** opus · **Cross-check:** gpt Agree, gemini Disagree → opus Insist

**Original finding:** In [Constructor.WiresDefaultRequestSerializerWithServiceRemotingRequestMessageHeaderKnownType](test/Services.Remoting/V2/BasicDataContractHeaderSerializerTest.cs#L31-L52), the round-trip cast `(ServiceRemotingRequestMessageHeader)DeserializeRequest(serialized)` already proves the known type is wired; asserting all five properties duplicates what `SerializeRequestHeader.ReturnsMessageHeaderContainingSerializedBytes` and `DeserializeRequestHeaders.ReturnsHeaderWithDeserializedFieldValues` already cover. Same for [UsesGivenSerializerForRequestHeaders](test/Services.Remoting/V2/BasicDataContractHeaderSerializerTest.cs#L58-L71): the `(CustomHeader)` cast plus `Custom` field assertion is what proves the user-supplied serializer was used; `MethodId` is incidental.

**gemini (Disagree):** The rule allows multiple assertions when they verify the same logical aspect ([test.instructions.md L247-L248](.github/instructions/test.instructions.md#L247-L248)), and constructor tests are discouraged only when they duplicate other member tests entirely ([L176-L179](.github/instructions/test.instructions.md#L176-L179)). The constructor tests exercise construction-specific serializer wiring (separate `new BasicDataContractHeaderSerializer()` SUT, `CustomHeader`-aware serializer). All-property assertions overlap with member round-trip tests but still verify the observable result of the constructor-selected serializer path. Leaner assertions would be acceptable but the existing ones aren't incorrect under repo rules.

**gpt (Agree):** Each test should verify a single logical aspect; the constructor-specific aspect is "default constructor wires `KnownType` appropriately." Asserting all 5 properties is redundant since round-tripping is already verified elsewhere. A single representative property is sufficient and clearer.

**opus (Insist):** Gemini's rule citation requires that the multiple assertions verify *the same specific* logical aspect, and that aspect itself must be narrow. The successful `(ServiceRemotingRequestMessageHeader)` cast at [line 48](test/Services.Remoting/V2/BasicDataContractHeaderSerializerTest.cs#L48) is what proves the known type is wired — without the registration, deserialization would not produce that concrete type. The five property assertions on `MethodId`/`InterfaceId`/`RequestId`/`MethodName`/`InvocationId` verify round-trip fidelity of header fields, which the member-level tests already cover for the same SUT type. For `UsesGivenSerializerForRequestHeaders`, the discriminator is `(CustomHeader)` + `Custom` — a field only the user-supplied serializer's `KnownTypes = [typeof(CustomHeader)]` could surface. `MethodId` adds nothing: it would round-trip identically through any serializer that handles `ServiceRemotingRequestMessageHeader`.

A human reviewer should decide whether to trim the constructor-test assertions to the discriminating cast (+ the `Custom` field for the custom-serializer test), or keep the existing fuller assertion sets.
