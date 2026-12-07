### ❓ Needs Human Review — Duplication: Build(proxyInterfaceType, …) repeated across nested classes
*(Reported by Opus as 💡; cross-check: Gemini Agree, GPT Disagree. Author insists after cross-check.)*

**Opus original**: L48-L50 and L80-L82 duplicate the same sut.Build(proxyInterfaceType, new[] { (InterfaceDescription)ActorEventInterfaceDescription.CreateUsingCRCId(proxyInterfaceType) }) snippet in two nested ctors; tests at L71-L74 and L84-L86 rebuild for `ITestEventWithArg`. Per [test.instructions.md](.github/instructions/test.instructions.md): `Place helpers applicable to multiple targets in their first common base class, below the test classes.` Suggested helper:

```csharp
ProxyGeneratorBuildResult Build(Type type) =>
    sut.Build(type, new[] { (InterfaceDescription)ActorEventInterfaceDescription.CreateUsingCRCId(type) });
```

**Gemini Agree**: Identical call across two nested ctors; lift to shared helper to remove duplication.

**GPT Disagree**: Repetition appears once per nested class setup; it is small, local, and keeps each nested class setup explicit. User scope does not automatically demand broad fixture cleanup.

**Opus Insist**: The snippet appears four times in the file (L49 ctor, L70-L72, L82, L117 ctor). GPT undercounted to two; the rule applies regardless of PR scope. A single-line base-class helper eliminates all four duplications.

A human should decide whether to apply the helper.

### ❓ Shadowing — local esult hides the constructor-initialized field (Opus, contested)

**Opus:** Lines 72-74 and 88-89 each declare `ProxyGeneratorBuildResult result = sut.Build(typeof(ITestEventWithArg), …);` shadowing the `result` field initialized for `ITestEvent` in the `AddInterfaceImplementations` constructor at lines 48-53. Consider renaming the local to e.g. `resultWithArg` to reduce reader cognitive load.

**GPT cross-check (Disagree):** Real shadowing exists, but no applicable repo rule prohibits it. Locals are tightly scoped to tests that intentionally build a different proxy interface than the fixture default and are used immediately in the same method. Renaming could be a small readability polish, but not a finding requiring a change.

**Gemini cross-check (Agree):** Shadowing obscures scope and intent; renaming the local (e.g., `resultWithArgs`) is the appropriate solution (splitting would violate the 1:1 SUT-member-to-test-class mapping).

**Opus re-evaluation (Insist):** No explicit rule bans local shadowing, but coding.instructions.md says `Make the code as informative and intuitive as possible.` A reader scanning the class sees a fixture field `result` built from `ITestEvent`, then a local `result` built from `ITestEventWithArg` — same identifier, different proxy type, no benefit from reusing the name. Renaming to `resultWithArg` is a near-zero-cost clarity win. Keep as 💡 suggestion, not required.

Human reviewer focus: decide whether to rename the shadowed locals.

### ❓ Shadowing — local esult hides the constructor-initialized field (Opus, contested)

**Opus:** Lines 72-74 and 88-89 each declare `ProxyGeneratorBuildResult result = sut.Build(typeof(ITestEventWithArg), …);` shadowing the `result` field initialized for `ITestEvent` in the `AddInterfaceImplementations` constructor at lines 48-53. Consider renaming the local to e.g. `resultWithArg` to reduce reader cognitive load.

**GPT cross-check (Disagree):** Real shadowing exists, but no applicable repo rule prohibits it. Locals are tightly scoped to tests that intentionally build a different proxy interface than the fixture default and are used immediately in the same method. Renaming could be a small readability polish, but not a finding requiring a change.

**Gemini cross-check (Agree):** Shadowing obscures scope and intent; renaming the local (e.g., `resultWithArgs`) is the appropriate solution (splitting would violate the 1:1 SUT-member-to-test-class mapping).

**Opus re-evaluation (Insist):** No explicit rule bans local shadowing, but coding.instructions.md says `Make the code as informative and intuitive as possible.` A reader scanning the class sees a fixture field `result` built from `ITestEvent`, then a local `result` built from `ITestEventWithArg` — same identifier, different proxy type, no benefit from reusing the name. Renaming to `resultWithArg` is a near-zero-cost clarity win. Keep as 💡 suggestion, not required.

Human reviewer focus: decide whether to rename the shadowed locals.

### ⚠️ Assertions — Use `Assert.IsType<T>` for runtime type verification (contradicts prior addressed finding)

Reported by **gemini** and **opus**.

> Replace `Assert.Same(typeof(ActorEventProxyGenerator), result.ProxyGenerator.GetType());` with `Assert.IsType<ActorEventProxyGenerator>(result.ProxyGenerator)`.

This contradicts the explicit prohibition in [test.instructions.md](.github/instructions/test.instructions.md#L520): *"Don't use `Assert.IsAssignableFrom<T>()` or `Assert.IsType<T>()`"*, and it contradicts a previously addressed finding from an earlier review iteration that replaced `Assert.IsType<...>` with `Assert.Same(typeof(...), x.GetType())`.

Human reviewer should decide whether to revert or keep current `Assert.Same`.
