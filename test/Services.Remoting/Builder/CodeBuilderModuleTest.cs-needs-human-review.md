#### ❓ Needs Human Review — Explicit variable type for `var description = ServiceInterfaceDescription.Create(...)`
*(reported by opus; cross-check: gpt Agree, gemini Disagree; author response: Insist)*

[CodeBuilderModuleTest.cs](test/Services.Remoting/Builder/CodeBuilderModuleTest.cs#L34) uses `var`. The next line uses an explicit `IReadOnlyDictionary<int, string> map = …`. The SUT method takes `InterfaceDescription`, not `ServiceInterfaceDescription`.

**Opus (Insist):** The rule's own ❌ example — `var foo = Environment.GetEnvironmentVariable("foo")` — has the type name `Environment` textually present in the RHS, yet still requires `string?` to be declared explicitly. That is the same shape as `var description = ServiceInterfaceDescription.Create(typeof(IDummy))`: a static call on a type whose name appears in the expression but is not the return type. The rule is about duplication of the *return type declaration*, not any textual token. Declaring `InterfaceDescription description = ServiceInterfaceDescription.Create(typeof(IDummy))` satisfies the rule without duplication and reads at the abstraction level of the method under test.

**GPT (Agree):** The RHS is a factory method call, so the declared type is not obvious locally. The next statement already uses an explicit interface-shaped type for the map. Choosing `InterfaceDescription` (not `ServiceInterfaceDescription`) matches the SUT contract.

**Gemini (Disagree):** The RHS expression `ServiceInterfaceDescription.Create(typeof(IDummy))` already includes the type `ServiceInterfaceDescription`; forcing an explicit declaration of the exact type would textually duplicate it. Repository rules do not mandate upcasting a variable to a base type when the instantiation type is already clear in the initializer.

A human should arbitrate whether the `csharp.instructions.md` duplication rule applies to type *tokens* appearing in any RHS expression or only to RHS forms that *declare/construct* the value's type (`new T()`, `default(T)`, `(T)x`, `T.Today`).

#### ❓ Needs Human Review — Coverage gap: `ReadOnlyDictionary<int, string>` wrapping in `GetMethodNameMap` is not exercised
**Reported by:** opus. **Cross-check:** gemini `Agree`, gpt `Agree` (with reservations on the specific remedy).

The SUT's final statement in [src/Services.Remoting/Builder/CodeBuilderModule.cs](src/Services.Remoting/Builder/CodeBuilderModule.cs#L33) is:

```csharp
return new ReadOnlyDictionary<int, string>(methodNameMap);
```

`ReturnsDictionaryMappingMethodIdToMethodName` in [test/Services.Remoting/Builder/CodeBuilderModuleTest.cs](test/Services.Remoting/Builder/CodeBuilderModuleTest.cs#L45-L53) asserts only `map.Count` and `map[method.Id]`. Mutation check: changing the return to `return methodNameMap` (a bare `Dictionary<int, string>`, which already implements `IReadOnlyDictionary<int, string>`) leaves all assertions passing.

**Remedy is contested:**

- **opus** suggested `_ = Assert.IsType<ReadOnlyDictionary<int, string>>(map);`.
- **gpt** disagreed with that specific fix, citing that [.github/instructions/test.instructions.md](.github/instructions/test.instructions.md) explicitly forbids `Assert.IsType<T>()` / `Assert.IsAssignableFrom<T>()`. If the wrapping's intent is "cannot be mutated even after casting to `IDictionary<int, string>`", the behavior should be asserted (e.g., cast to `IDictionary<int, string>` and expect `NotSupportedException` on mutation) rather than the runtime type. If the wrapping is purely an implementation detail of an internal API (return type is already `IReadOnlyDictionary<,>`), the gap is reasonable to leave as-is.
- **gemini** agreed the gap is real and acknowledged the remedy is optional given the already-read-only declared contract.

Human reviewer should decide whether the wrapping is intended as an observable immutability guarantee (then add a behavior assertion via mutation through `IDictionary<int, string>`) or is purely implementation detail (then leave uncovered and acknowledge as a known gap).

#### ❓ Needs Human Review — Add in-body explanation to `[Fact(Explicit = true)]` SUT-bug tests
**Reported by:** gpt. **Cross-check:** opus `Agree`, gemini `Disagree`. Author response: gpt `Insist`.

The two explicit tests (`Constructor.ThrowsArgumentNullExceptionWhenCodeBuilderIsNull` and `GetMethodNameMap.ThrowsArgumentNullExceptionWhenInterfaceDescriptionIsNull`) have short `// TODO: SUT bug. Missing argument validation` header comments but no in-body explanation of the failure mode.

**gpt (Insist):** [.github/instructions/test.instructions.md](.github/instructions/test.instructions.md) requires the short TODO and a detailed in-body explanation as separate, both-required items: "Keep the `// TODO: {Reason}` short and single-line" and (separately) "Include detailed explanation of the exclusion in the body of the test method." / "Add comments to explain why the test code demonstrates a problem." / "Use Assert messages, when available." Recommendation: add a brief in-body comment to each explicit test explaining the current failure mode (e.g., that the constructor stores `null` and consumers later throw a low-level exception; that `GetMethodNameMap(null)` currently dereferences `interfaceDescription` and throws `NullReferenceException`), or supply `Assert.Throws` messages.

**opus (Agree):** Cited the same Special Cases section requiring both a short TODO header and a detailed in-body explanation.

**gemini (Disagree):** Reads the rule as only requiring the short TODO header, with no separate in-body explanation requirement.

A human should rule on the interpretation of the *Special Cases* section in test.instructions.md and decide whether to require the in-body explanation for these two tests.
