# Needs Human Review: NotifyStateManagerSingleEntityChangedEventArgs.cs

## ⚠️ Documentation — Duplicate `action` parameter documentation can be inherited

**Reported by `gemini`. Cross-check: `gpt` Agree, `opus` Agree. Elevated from 💡 to ⚠️.**

The `action` parameter description on the `NotifyStateManagerSingleEntityChangedEventArgs`
constructor is identical to the `action` parameter description on the base
`NotifyStateManagerChangedEventArgs` constructor. The reviewers recommended converting it to:

```csharp
/// <inheritdoc path="/param[@name=''action'']" cref="NotifyStateManagerChangedEventArgs(NotifyStateManagerChangedAction)"/>
```

### Why this finding is blocked (coder + maintainer verification)

The suggested fix does **not** build. Applying it and building
`Microsoft.ServiceFabric.Data.Interfaces.csproj -c Release` produces **CS1573** on both
`net462` and `net8.0` (treated as errors via warnings-as-errors):

```
NotifyStateManagerSingleEntityChangedEventArgs.cs(30,45): error CS1573:
Parameter ''action'' has no matching param tag in the XML comment for
''...NotifyStateManagerSingleEntityChangedEventArgs(ITransaction, IReliableState, NotifyStateManagerChangedAction)''
(but other parameters do)
```

The `gpt` and `opus` cross-check claims that the mixed form "built with 0 warnings" /
"compiles with zero warnings" are **empirically incorrect** — reproduced the error directly.

Root cause is the limitation documented in `docs.instructions.md` InheritDoc section:
the C# compiler does not treat `<inheritdoc>` as equivalent to `<param>`, and forces all
parameters to use the same element type. The rule supports inheriting params only in the
*simplifying* direction — document the member with the **most** parameters and inherit in
simpler overloads, "but not the other way around." Here the relationship is inverted: the
base constructor has 1 parameter (`action`) while the derived constructor has 3
(`transaction`, `reliableState`, `action`), so the pattern does not apply.

### Recommendation

Leave the duplicate `<param name="action">` as-is. It builds clean and the wording is
consistent with the base. No change required.

### Decision needed

- [ ] Accept recommendation (keep duplicate `<param>`, close finding), or
- [ ] Provide an alternative approach.
