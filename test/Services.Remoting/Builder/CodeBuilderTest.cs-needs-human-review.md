#### ❓ Needs Human Review — Missing explicit test for null `codeBuilderNames` constructor argument

Originally reported by GPT (⚠️), separately noted by Opus (📝). Cross-check: Gemini Agree, Opus Disagree (out-of-scope). GPT re-evaluated and chose `Insist`.

`CodeBuilder`'s protected constructor at [src/Services.Remoting/Builder/CodeBuilder.cs#L20](src/Services.Remoting/Builder/CodeBuilder.cs#L20) stores `codeBuilderNames` without validation; the value is exposed through `ICodeBuilder.Names` at [src/Services.Remoting/Builder/CodeBuilder.cs#L27](src/Services.Remoting/Builder/CodeBuilder.cs#L27) and dereferenced by downstream builders. Passing null defers failure to later consumers instead of failing at the API boundary. [test.instructions.md](.github/instructions/test.instructions.md) calls for "explicit tests to demonstrate SUT bugs" with `[Fact(Explicit = true)] // TODO: SUT bug. ...`, separately forbidding inline fixes.

GPT''s recommendation: add `Constructor.ThrowsArgumentNullExceptionWhenCodeBuilderNamesIsNull` marked `[Fact(Explicit = true)]` documenting the missing validation, without changing production code (SUT fixes remain out of scope).

Opus''s counter: the user''s task explicitly excludes SUT bug fixes / testability changes; no test action either.

Human reviewer should decide whether documenting the missing-validation SUT bug via an explicit test is within scope of the current task, since `test.instructions.md` would normally require it.

#### ❓ Visibility — `TestCodeBuilder` members declared `internal` are effectively `private` — Opus (insists after cross-check disagreement)

**Opus (original):** `TestCodeBuilder` is a `sealed` (implicitly `private`) class nested inside `CodeBuilderTest`. Its six members declared `internal` at [test/Services.Remoting/Builder/CodeBuilderTest.cs](test/Services.Remoting/Builder/CodeBuilderTest.cs#L203-L213) are accessed only from sibling nested classes of the same enclosing `CodeBuilderTest`, which can reach `private` members across nested types within the same enclosing type. The `internal` modifier is therefore broader than the member''s effective visibility. Per [csharp.instructions.md](.github/instructions/csharp.instructions.md): "Make member visibility specifiers represent the actual member visibility" and "Don''t specify optional visibility keywords". Suggested change: drop `internal` from the three `Func<Type, …> OnBuild*` fields and the three `readonly List<Type> Build*Calls` fields. Verified that `private` access from sibling nested classes compiles (terminal-history probe exited 0).

**GPT cross-check — Agree:** Workspace-wide search shows external access sites are sibling nested test classes under the same enclosing `CodeBuilderTest`. No evidence `internal` is required.

**Gemini cross-check — Disagree:** Claims sibling nested classes cannot reach `private` members of another nested type in C# (would produce CS0122); states the `internal` keyword is functionally required to compile.

**Opus re-evaluation — Insist:** The C# language specification grants a nested type access to private members of every type nested in any of its enclosing types — sibling nested types within the same enclosing type *can* access each other''s private members. The terminal probe in this session confirms this. Recommendation stands: drop `internal` from the three `OnBuild*` fields and the three `Build*Calls` fields.

#### ❓ Needs Human Review — `Names.ReturnsValuePassedToConstructor` test name does not reference the parameter *(reported by opus, supported by gpt, disputed by gemini; opus insists)*

At [test/Services.Remoting/Builder/CodeBuilderTest.cs](test/Services.Remoting/Builder/CodeBuilderTest.cs#L195) the test reads `Names.ReturnsValuePassedToConstructor`. The assertion at [test/Services.Remoting/Builder/CodeBuilderTest.cs](test/Services.Remoting/Builder/CodeBuilderTest.cs#L198) compares `sut.Names` against the `codeBuilderNames` constructor parameter from [src/Services.Remoting/Builder/CodeBuilder.cs](src/Services.Remoting/Builder/CodeBuilder.cs#L19).

- **opus (original):** [.github/instructions/test.instructions.md](.github/instructions/test.instructions.md#L244) "Refer to a SUT parameter by its name" applies. `ReturnsCodeBuilderNamesPassedToConstructor` would name the asserted parameter explicitly. Non-blocking.
- **gpt (cross-check):** Agree — the rule and the example (`ReturnsTrueWhenObjIsNull` for `Equals(object obj)`) support naming the parameter.
- **gemini (cross-check):** Disagree — claims no such rule exists, and that the enclosing `Names` class already provides context, making the rename verbose.
- **opus (insist):** The rule does exist at L244 of `test.instructions.md`, and the rule''s own example (`Equals` class → `ReturnsTrueWhenObjIsNull`) demonstrates that the enclosing class context does not exempt the test from naming the parameter. Current name uses the generic word "value" where a specific parameter name is available.

A human should decide whether to apply the rename.
