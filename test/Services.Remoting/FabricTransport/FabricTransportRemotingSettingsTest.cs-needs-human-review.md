#### ❓ New file not on `net472` compile allowlist
Reported by **gpt**. Cross-check: **opus — Abstain** (gemini did not raise).

The test project [test/Services.Remoting/Microsoft.ServiceFabric.Services.Remoting.Tests.csproj](test/Services.Remoting/Microsoft.ServiceFabric.Services.Remoting.Tests.csproj#L20) removes all `*.cs` from the `net472` build and includes only a small allowlist. The new file is not on it. `CONTRIBUTING.md` ([#L20](CONTRIBUTING.md#L20)) and `test.instructions.md` (~L427) call for coverage on every target framework. opus abstained noting the allowlist appears to be a curated, opt-in set — other recently added tests in this branch (e.g., `FabricTransportRemotingCallbackMessageHandlerTest`, several `Exception*Test` files) were also not added — so omission may match an established convention rather than be a defect. A human should decide whether to extend the allowlist for these settings tests or document the convention.

### ❓ `GetInternalSettings` nested test class
*Reported by `gemini`. Cross-checked: `gpt` Agree, `opus` Disagree. `gemini` Insisted.*

`gemini` original: Per `test.instructions.md` ("Define tests verifying constructor/method/property `foo` in a nested class named `foo`"), the internal `GetInternalSettings` method must have its own nested test class. Currently it is tested inside `Constructor_FabricTransportSettings` via `StoresGivenFabricTransportSettings`.

Suggested change:
```csharp
public sealed class GetInternalSettings : FabricTransportRemotingSettingsTest
{
    [Fact]
    public void ReturnsGivenFabricTransportSettings() => Assert.Same(transportSettings, sut.GetInternalSettings());
}
```

`gpt` cross-check: Agree. "`GetInternalSettings()` is an internal SUT member with directly observable behavior. The current assertion is grouped under the constructor rather than the member whose behavior is being asserted." Cites src/Services.Remoting/FabricTransport/FabricTransportRemotingSettings.cs#L273-L276 and test.instructions.md#L167, #L171, #L175-L177.

`opus` cross-check: Disagree. "`GetInternalSettings` has no logic of its own to test (just `return this.fabricTransportSettings`). A dedicated nested class would contain a single trivial duplicate of the constructor assertion, violating the container-overhead rule from `coding.instructions.md` ('Don't create a container... until you have 3 or more items to justify its overhead.'). Placing the assertion under the constructor test correctly attributes the behavior being verified."

`gemini` Insist: "(1) The container-overhead rule explicitly scopes itself to 'namespace, folder, section' — it does not apply to C# classes, and the same rule encourages 'breaking up the code into multiple functions, classes, etc.'; if it applied to nested test classes, virtually every existing per-property nested class with one test would violate it. (2) `test.instructions.md` requires a nested class for *every* SUT member with observable behavior with no exception for trivial members. (3) `test.instructions.md` says: 'Don't test code storing parameters in `private` fields for other SUT members. Private storage logic is verified indirectly by the tests of the consuming members.' — meaning the assertion belongs in the consuming member's class (`GetInternalSettings`), not the constructor's." Recommendation: move and rename `StoresGivenFabricTransportSettings` into a `GetInternalSettings` nested class.

Human reviewer should decide whether `GetInternalSettings` (a trivial accessor used as a probe for constructor storage) warrants its own nested test class per the strict reading of `test.instructions.md`, or whether keeping the assertion under `Constructor_FabricTransportSettings` is acceptable.
