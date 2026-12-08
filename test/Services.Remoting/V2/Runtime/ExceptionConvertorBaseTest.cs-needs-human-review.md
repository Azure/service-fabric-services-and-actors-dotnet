#### ⚠️ C# Guidelines — Expression-bodied member (IDE0022)

**Reported by:** `gemini`. **Cross-check:** `gpt` Agree, `opus` Agree.

[test/Services.Remoting/V2/Runtime/ExceptionConvertorBaseTest.cs](test/Services.Remoting/V2/Runtime/ExceptionConvertorBaseTest.cs#L36) — `ThrowsNullReferenceExceptionWhenExceptionIsNull` has a single-statement block body with `_ = Assert.Throws<...>(...)`. `csharp.instructions.md` requires expression-bodied members where they eliminate curly braces, and [.editorconfig](.editorconfig#L127) sets `csharp_style_expression_bodied_methods = true:warning`. Convert to expression body; the `_ =` discard becomes redundant because the void expression-bodied method implicitly discards the return value.

```csharp
[Fact(Explicit = true)] // TODO: SUT bug. GetInnerExceptions does not validate exception; null dereference throws NullReferenceException.
public void ThrowsNullReferenceExceptionWhenExceptionIsNull() =>
    Assert.Throws<NullReferenceException>(() => sut.GetInnerExceptions(null));
```

**Coder refused:** conflicts with previously-addressed finding (commit 480cd567) that converted to block body to satisfy test.instructions.md requirement for in-body explanation of `[Fact(Explicit = true)]` tests.

