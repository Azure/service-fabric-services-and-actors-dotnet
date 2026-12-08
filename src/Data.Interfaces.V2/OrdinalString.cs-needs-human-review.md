#### ❓ Bugs vs Exceptions — `GetHashCode` documents a known-bug throw as contract

**Author (`opus`):**

[OrdinalString.cs](src/Data.Interfaces.V2/OrdinalString.cs#L150-L156) documents the throw on `default`/null-constructed instances:

```csharp
/// <inheritdoc/>
/// <exception cref="NullReferenceException">
/// The <see cref="OrdinalString"/> is <c>default(OrdinalString)</c> or was created from a <see langword="null"/> <see cref="string"/>.
/// </exception>
public override int GetHashCode()
```

and the type-level `<remarks>` likewise states "`GetHashCode` throws because it dereferences the value." ([OrdinalString.cs](src/Data.Interfaces.V2/OrdinalString.cs#L22)).

The tension:
- The **Exceptions** guidance in [docs.instructions.md](.github/instructions/docs.instructions.md) says "Document all exceptions thrown directly by the member." The `NullReferenceException` is thrown directly (the `this.value.` dereference), so by this rule the current docs are correct. This is exactly the basis on which prior commit `ffa5039` added it.
- The **Bugs** guidance in the same file says "Use XML doc comments to describe the **intended** behavior, not the buggy behavior." The [V2 README](src/Data.Interfaces.V2/README.md#L11-L12) now authoritatively states this throw "violates the `Equals`/`GetHashCode` contract and is a known bug" — `default.Equals(default)` returns `true`, so a consistent hash (not a throw) is the intended behavior. Under this rule, documenting the `NullReferenceException` as a normal `<exception>`/`<remarks>` describes buggy behavior, which the instruction says not to do.

Why uncertain rather than asserting a fix:
- Following **Bugs** strictly would mean removing the `<exception>` and the "GetHashCode throws" remark and documenting the *intended* behavior instead — but that would describe behavior the current implementation does not exhibit (the implementation fix is explicitly out of scope), risking surprising users who hit the throw today.
- This reverses a finding resolved by multi-model consensus in commit `ffa5039`. Per the task's rules, a resolved finding may be contradicted only when a newer instruction supports it; the **Bugs** guidance plausibly does, but the two guidance sections genuinely conflict for a known-bug-that-can't-be-fixed-here, which is a judgment call.

What a human should decide: whether, for a documented known bug that cannot be fixed in this change, the doc should (a) keep warning users about the actual `NullReferenceException` (current state, satisfies "Exceptions"), or (b) describe the intended hash behavior and rely on the README/bug-test to track the defect (satisfies "Bugs"). If (a) is chosen, the docs are already correct and the verdict becomes ✅.

**Cross-check — `gemini`: `Agree`** — favors option (b): remove the buggy exception documentation and describe the intended hash code behavior, citing that the "Bugs" instruction (commit `e402bd6b`, Jun 23, 2026) is newer than `ffa5039` (Jun 18, 2026) and the task says to follow newer instructions over older commit decisions.

**Cross-check — `gpt`: `Agree`** — favors an explicit human/instruction-level decision clarifying whether known direct low-level exceptions must still appear in `<exception>` XML comments.

**Synthesis note:** All three models agree this is a real, unresolved policy conflict. They diverge on the remedy — `gemini` favors option (b) outright, while `opus` and `gpt` favor an explicit human/instruction-level decision — so the finding stays at `❓ Needs Human Review`. If a human chooses option (a), the documentation is already correct and the verdict becomes ✅.
