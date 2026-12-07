#### ❓ Needs Human Review — Missing coverage for event method parameter paths
*Reported by gpt; cross-check: opus Agree, gemini Disagree; gpt Insists*

**Original finding (gpt):** The tests only exercise `IValidEvent.Notify()` (no parameters). `ActorEventInterfaceDescription.Create` / `CreateUsingCRCId` synchronously construct the inherited `InterfaceDescription` state, which calls `MethodDescription.Create` for every interface method, which in turn calls `MethodArgumentDescription.Create`. That path has observable branches for normal parameters, trailing `CancellationToken`, token-out-of-order, and rejection of `out`/`in`/optional/`params`. The existing tests already treat inherited validation (non-void, generic, overloaded, var-args) as in scope. The repo currently has no `MethodDescriptionTest` or `MethodArgumentDescriptionTest`, so these branches are uncovered in practice. Cites `test.instructions.md` rule to cover every independently reachable branch in the target path. Suggests adding tests for both factories covering: valid normal-parameter method; valid trailing-`CancellationToken`; invalid token-followed-by-param; invalid `out`/optional/`params`.

**opus Agreed:** `MethodDescription` is `internal` and has no dedicated test file; branches are reachable only through callers like the SUT. The cited rule mandates branch coverage through this SUT.

**gemini Disagreed:** `test.instructions.md` says "Don't test the behavior of SUT's dependencies (other types), only that they are called" and "Verifying the behavior of an external dependency is still out of scope - that dependency is a different type with its own contract and test suite." `MethodDescription` and `MethodArgumentDescription` are separate product types with their own contracts; re-verifying their parameter-parsing branches here is out of scope.

**gpt''s response after re-evaluation (Insist):** The boundary rule about external dependencies is correct in general, but here construction of inherited state is how the SUT produces its observable `Methods` result; it is not an optional collaborator call. The existing test already covers other base-construction validation (generic / overloaded / non-void / var-args) through the same path. A reasonable alternative remediation is to add focused `MethodDescription` / `MethodArgumentDescription` test files instead of expanding this one.

**Human reviewer should decide:** whether parameter-handling branches in `MethodDescription` / `MethodArgumentDescription` belong in `ActorEventInterfaceDescriptionTest`, in dedicated test classes for those types, or are acceptably out of scope for this PR.

#### ❓ Needs Human Review — Missing explicit test pinning `IsInterface` validation gap
*Reported by gemini (⚠️); cross-check: opus Agree, gpt Disagree; gemini Insists.*

**Original finding (gemini):** `EnsureActorEventInterface` does not verify `actorEventInterfaceType.IsInterface`; it only checks `GetInterfaces().Length == 1` and the first element. Suggests a `[Fact(Explicit = true)]` placeholder documenting the SUT defect, analogous to the existing explicit tests:

```csharp
class ClassEvent : IActorEvents { public void Notify() { } }

[Fact(Explicit = true)] // TODO: SUT bug.
public void ThrowsArgumentExceptionWhenActorEventInterfaceTypeIsAClass() =>
    AssertThrowsForInvalidInterface(typeof(ClassEvent));
```

**opus Agreed:** `EnsureActorEventInterface` lacks the `IsInterface` guard. A class won''t actually succeed at construction — `GetMethods()` on a class includes inherited `Object` members and `EnsureReturnsVoid` throws with a misleading message about return type rather than the real problem. The suggested `AssertThrowsForInvalidInterface` would fail today, which is exactly what `[Fact(Explicit = true)]` is being used for elsewhere in this file. Adding tests-only is in scope; only SUT changes are out of scope.

**gpt Disagreed:** The "class is allowed" premise is wrong. Both factories call `EnsureActorEventInterface` and then construct `InterfaceDescription`, which validates every method returned by `GetMethods()`. For a class, that includes `ToString`/`Equals`/`GetHashCode`, so `EnsureReturnsVoid` rejects it before a description is returned. The suggested assertion (message contains `IActorEvents`) would fail today because the actual exception is about return type, not interface.

**gemini''s response after re-evaluation (Insist):** gpt''s mechanism is correct but reinforces the latent defect: the SUT throws the wrong exception for the wrong reason, hiding the omission of the `IsInterface` check. Documenting this with `[Fact(Explicit = true)]` aligns with the established pattern in this file where other missing validations are already captured as explicit tests, so the contract can be properly tightened later.

**Human reviewer should decide:** whether to add an explicit-test placeholder for the missing `IsInterface` validation in `EnsureActorEventInterface`, given (a) the user''s "no SUT bug fixes" scope vs. tests-only additions, (b) precedent of pinning known defects via `[Fact(Explicit = true)]` already established in this file, and (c) that the suggested assertion would fail today against a misleading-but-real exception path.

#### ❓ Test Ordering — Position of `ThrowsArgumentNullExceptionWhenActorEventInterfaceTypeIsNull` *(reported by Gemini)*

**Original finding (Gemini):** Move the `ThrowsArgumentNullExceptionWhenActorEventInterfaceTypeIsNull` test method higher within both the `Create` and `CreateUsingCRCId` nested classes — immediately after the happy-path tests, before the other `ArgumentException` edge cases. `test.instructions.md` says *"Order test methods so that collapsed definitions form description of the SUT, mirroring its doc comments and implementation"* and *"Place tests of inputs, edge cases and outputs next."* Parameter null checks are conceptually the first line of validation; their tests should be the first negative tests.

**Cross-check — GPT (Agree):** Both `Create` and `CreateUsingCRCId` call `EnsureActorEventInterface` before constructing the description, and that validation immediately dereferences `actorEventInterfaceType.GetInterfaces()`. A future correct null guard would belong before that dereference, making the null test the first negative input test after the happy-path behavior.

**Cross-check — Opus (Disagree):** The cited rules also include *"Place remaining tests in the approximate order of the code they are verifying"* and *"Place tests targeting related code/conditions together."* The current order reflects a deliberate grouping: happy path → interface-shape validation (driven by `EnsureActorEventInterface`) → method-shape validation → two `[Fact(Explicit = true)]` bug-documenting tests at the end. Grouping the two skipped, bug-documenting tests together keeps the active edge-case suite uninterrupted. The null-argument test is explicitly noted as failing because `Create`/`CreateUsingCRCId` *don''t* perform that validation today.

**Gemini''s response to cross-check — Insist:** The other `Explicit` test (var-args) belongs at the bottom because it is a method-shape validation, naturally grouping with the preceding method-related tests. The null test, by contrast, documents the first line of parameter validation per the expected API contract. Per `test.instructions.md`, tests serve as an "executable equivalent of the `<param>`, `<exception>` and `<returns>` docs". Placing a test out of logical order merely because the SUT is currently defective undermines its value as executable documentation; when the bug is fixed and `Explicit` is removed, the test should already reside in its correct logical position.

A human reviewer should decide whether the null-argument test belongs at the top of the negative-test sequence (matching contract order) or at the bottom alongside the other `Explicit` bug placeholder (matching current grouping of skipped tests).
