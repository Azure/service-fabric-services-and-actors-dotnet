### ❓ IDE0058 — Unused expression value on `Assert.Single` (and `Assert.Contains`)

**Reported by:** Gemini (⚠️), corroborated by Opus on cross-check.

**Gemini''s original finding:**
> `Assert.Single(IEnumerable<T>)` returns the single item found. Because the return value is discarded, it generates `IDE0058`. Locations: lines 51 and 62 (`Assert.Single(listeners);`). Fix with discard `_ = Assert.Single(listeners);`, or collapse into a single stronger assertion:
> ```csharp
> Assert.Equal([ServiceRemotingProviderAttribute.DefaultWrappedMessageStackListenerName], listeners.Keys);
> ```

**Cross-check — GPT (Disagree):**
> Ran `dotnet build ... --framework net10.0 -nologo -v:m`. Build succeeded with `0 Warning(s), 0 Error(s)`. VS Code diagnostics for the file also reported no diagnostics. The style rule is enabled (`.editorconfig` line 68, `EnforceCodeStyleInBuild=true` on the test project), but the build did not emit IDE0058.

**Cross-check — Opus (Agree, after revising):**
> Initial incremental build output was stale. Running `dotnet build ... --no-incremental` produces:
> ```
> FabricTransportServiceRemotingProviderAttributeTest.cs(51,13): warning IDE0058: Expression value is never used
> FabricTransportServiceRemotingProviderAttributeTest.cs(52,13): warning IDE0058: Expression value is never used
> FabricTransportServiceRemotingProviderAttributeTest.cs(62,13): warning IDE0058: Expression value is never used
> FabricTransportServiceRemotingProviderAttributeTest.cs(63,13): warning IDE0058: Expression value is never used
> ```
> Note: lines 52 and 63 (`Assert.Contains`) emit the same warning and should be fixed together. Coding rules apply since the file is newly added.

**Gemini''s response to cross-check (Insist):**
> GPT''s contradictory conclusion relied on an incremental build that suppressed analyzer diagnostics from the cache. A forced compilation (`--no-incremental`) correctly emits all four IDE0058 warnings. Style rules are enforced via `EnforceCodeStyleInBuild` in the test project. Standing by the finding.

### ❓ IDE0300 — Collection initialization can be simplified at line 74

**Reported by:** Gemini (⚠️), corroborated by Opus on cross-check.

**Gemini''s original finding:**
> The codebase targets `net10.0` and uses C# 12 collection expressions. Replace
> ```csharp
> new[] { ServiceRemotingProviderAttribute.DefaultV2listenerName, ServiceRemotingProviderAttribute.DefaultWrappedMessageStackListenerName }
> ```
> with
> ```csharp
> [ServiceRemotingProviderAttribute.DefaultV2listenerName, ServiceRemotingProviderAttribute.DefaultWrappedMessageStackListenerName]
> ```
> to resolve IDE0300. Driven by `.editorconfig` line 108 (`dotnet_style_prefer_collection_expression = when_types_loosely_match:warning`).

**Cross-check — GPT (Disagree):**
> Same incremental build evidence — `0 Warning(s), 0 Error(s)`, no IDE0300 in output.

**Cross-check — Opus (Agree, after revising):**
> Non-incremental build emits `FabricTransportServiceRemotingProviderAttributeTest.cs(74,17): warning IDE0300: Collection initialization can be simplified`.

**Gemini''s response to cross-check (Insist):**
> Confirmed by `--no-incremental` build output. Standing by the finding.
