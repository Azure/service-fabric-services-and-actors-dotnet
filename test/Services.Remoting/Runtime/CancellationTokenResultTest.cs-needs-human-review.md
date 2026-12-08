#### ❓ Target Framework Coverage — Test is not discovered on `net472`

Reported by `gpt`; cross-check `Agree` from both `gemini` and `opus`.

The Services.Remoting test project targets `net10.0;net9.0;net8.0;net472` via [test/Directory.Build.props](test/Directory.Build.props#L4), while the product targets `net8.0;net462` in [src/Services.Remoting/Microsoft.ServiceFabric.Services.Remoting.csproj](src/Services.Remoting/Microsoft.ServiceFabric.Services.Remoting.csproj#L4) — so the `net472` test TFM is what exercises the shipping `net462` product binary. However, [test/Services.Remoting/Microsoft.ServiceFabric.Services.Remoting.Tests.csproj](test/Services.Remoting/Microsoft.ServiceFabric.Services.Remoting.Tests.csproj#L20-L24) does `<Compile Remove="**\*.cs" />` for `net472` and re-includes only `ServiceRemotingProviderAttributeTest.cs` and `AssemblyInfo.cs`. As a result [test/Services.Remoting/Runtime/CancellationTokenResultTest.cs](test/Services.Remoting/Runtime/CancellationTokenResultTest.cs) is not compiled into the `net472` test binary, which conflicts with the "Every `TargetFramework`" coverage rule in [.github/instructions/test.instructions.md](.github/instructions/test.instructions.md).

Evidence: `dotnet test ... --filter-class *CancellationTokenResultTest*` passes 9 tests across `net8.0`/`net9.0`/`net10.0`; `net472` discovers zero matching tests.

Cross-check (`gemini`): "Agree. The exclusion of test files for a specific target framework circumvents this directive, leaving the corresponding product binary (e.g., `net462`) inadequately tested for those SUT components."

Cross-check (`opus`): "Agree. The cited rule is unambiguous… There is nothing in the test that should be net472‑incompatible (it tests a plain internal POCO), so excluding it would need an explicit justification that isn't present." Suggested fix: add `<Compile Include="Runtime\CancellationTokenResultTest.cs" />` to the `'$(TargetFramework)' == 'net472'` `ItemGroup`.

Human reviewer should decide whether to opt the new test into the `net472` include list (preferred, since it's a pure POCO test and a test-project-only change within scope) or document an explicit policy reason for excluding new Services.Remoting tests from `net472`.
