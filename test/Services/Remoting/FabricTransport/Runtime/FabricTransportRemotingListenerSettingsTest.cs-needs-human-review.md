### ❓ Test placement — File lives under `test/Services/`, not `test/Services.Remoting/` *(gpt; opus disagreed; gpt insists)*

> **gpt (original):** The file is at `test/Services/Remoting/FabricTransport/Runtime/...`, but the conventional owner for tests of types in `src/Services.Remoting/` is `test/Services.Remoting/Microsoft.ServiceFabric.Services.Remoting.Tests.csproj`. Running `dotnet run --project test/Services.Remoting/Microsoft.ServiceFabric.Services.Remoting.Tests.csproj -- -class "*FabricTransportRemotingListenerSettingsTest*"` discovers `Total: 0`.
>
> **gemini (cross-check):** Agree. The file is outside the `Services.Remoting.Tests` project tree and therefore not compiled by it.
>
> **opus (cross-check):** Disagree. The file does compile — under `test/Services/Microsoft.ServiceFabric.Services.Tests.csproj`, whose root namespace is `Microsoft.ServiceFabric.Services` and which has a `ProjectReference` to `Services.Remoting.csproj`. The "not compiled" claim is incorrect.
>
> **gpt (re-evaluation): Insist.** Conceded that the file *is* compiled (by `Services.Tests`), but insisted the placement is still wrong: `src/Services.Remoting/` pairs with `test/Services.Remoting/`, and a test for a Remoting product type belongs in the matching Remoting test project for ownership, discoverability, and consistency with the user's request ("Test … in `Microsoft.ServiceFabric.Services.Remoting.csproj`").

A human reviewer should decide whether this test should be moved to `test/Services.Remoting/FabricTransport/Runtime/` along with adjusting the namespace, or whether placement under `test/Services/` is intentional.

### ⚠️ Explicit Test Documentation — Placeholder bodies omit the required explanation

Reported by **gemini** and **gpt** independently.

The explicit placeholders place the explanation as a `// TODO` comment alongside the `[Fact(Explicit = true)]` attribute and immediately throw `NotImplementedException`. [test.instructions.md](.github/instructions/test.instructions.md) requires: *"Include detailed explanation of the exclusion in the body of the test method. Add comments to explain why the test code demonstrates a problem. Use `Assert` messages, when available."* Move the explanation into the method body and prefer `Assert.Fail("...")` over `throw new NotImplementedException()` so the explanation appears in the failure message if the explicit flag is ever flipped.

**Coder note:** Conflicts with 	est.instructions.md line 508 which currently mandates 	hrow new NotImplementedException() for SUT testability limitations. Resolution requires either updating 	est.instructions.md or only applying the comment-movement portion. Human review needed.

#### ❓ Needs Human Review — `GetInternalSettings.ReturnsListenerSettingsCarryingDelegatedProperties` overlap with property setter tests (opus 💡 → Insist; gemini Agree, gpt Disagree)

Original finding (opus): The test sets seven SUT properties and re-asserts each on the returned `FabricTransportListenerSettings`. The unique behavior of `GetInternalSettings` is "returns the wrapped instance"; per-property delegation is already covered by each property's setter test. test.instructions.md: *"Each test method should verify a single logical aspect of a single member of the SUT."*

Cross-check — gemini Agree: SUT is a one-line return of the field; per-property assertions overlap with each property's dedicated test, contradicting *"Don't write a test whose failure conditions overlap with another test."* gpt Disagree: test.instructions.md allows multiple assertions verifying one aspect; "GetInternalSettings returns a `FabricTransportListenerSettings` that carries the delegated properties" is a coherent single aspect, since `GetInternalSettings` is a separate observation point exposing the transport settings consumed by the runtime.

Author response (opus, Insist): The SUT body is `return this.listenerSettings;` ([FabricTransportRemotingListenerSettings.cs L292-L295](src/Services.Remoting/FabricTransport/Runtime/FabricTransportRemotingListenerSettings.cs#L292-L295)). Each property's getter already reads from `this.listenerSettings.X`, so the round-trip in each setter test already proves "value reaches `listenerSettings`". Once `GetInternalSettings` is shown to return that same object, six of the seven assertions can only fail when a corresponding property setter test also fails — exactly the overlap the rules forbid (*"If one test can never fail without the other also failing, one of these tests duplicates the other"*). Recommendation stands: trim to a single representative property assignment+assertion (or reference-identity check probed via one property).

Human reviewer should decide whether to (a) trim per opus/gemini, or (b) keep per gpt's "single coherent aspect" framing.

#### ❓ Needs Human Review — Naming inconsistency in `RemotingExceptionDepth` test methods
*(opus 💡 → Insist; gpt Agree, gemini Disagree)*

Original finding (opus): `RemotingExceptionDepth.IsSetToGivenPositiveValue` doesn't mirror its sibling tests `IsSetToMaxValueWhenValueIsZero` and `IsSetToMaxValueWhenValueIsNegative`, which follow `IsSetTo<X>WhenValueIs<Y>`. Rename to `IsSetToGivenValueWhenValueIsPositive`.

Cross-check — gpt Agree: low-risk naming cleanup; mirrors the condition/result pattern. gemini Disagree: test.instructions.md only requires names to form valid English sentences with the class name, which the current name does — peer-pattern consistency is not a prescribed rule.

Author response (opus, Insist): test.instructions.md explicitly says *"Refer to a SUT parameter by its name"* (e.g., `ReturnsTrueWhenObjIsNull`). The two peers do this via `WhenValueIs...`; the outlier collapses the parameter reference into an adjective. This is a direct application of the parameter-naming rule that gemini's "valid English sentences" framing overlooked. Renaming satisfies both rules and makes the trio describe the setter's branches coherently.

Human reviewer should decide whether the parameter-naming rule applies strictly enough here to warrant the rename.
