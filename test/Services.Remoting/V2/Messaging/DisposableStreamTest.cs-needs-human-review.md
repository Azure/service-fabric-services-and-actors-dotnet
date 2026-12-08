### ❓ Needs Human Review — `fuzzy.Enum<SeekOrigin>()` in `Seek.ReturnsValueFromStreamImplementation`

Reported by `gemini`; cross-checked: `gpt` Agree, `opus` Disagree; `gemini` Insisted.

**`gemini` (original):** Per `.github/instructions/fuzzy.instructions.md` (§ Guidelines), tests should not assert on or verify fuzzy values from limited sets like `bool` and `enum`: "A fuzzy value picked from a limited set is likely to match the value expected by test regardless of the logic being tested. This can produce false negatives and flaky tests." Instead, a `[Theory]` must be used.
- `test/Services.Remoting/V2/Messaging/DisposableStreamTest.cs#L174` — `readonly SeekOrigin origin = fuzzy.Enum<SeekOrigin>();` should be removed.
- `test/Services.Remoting/V2/Messaging/DisposableStreamTest.cs#L176-L188` — `ReturnsValueFromStreamImplementation` should become a `[Theory]` with `[InlineData]` for `SeekOrigin.Begin`, `SeekOrigin.Current`, and `SeekOrigin.End`, with `SeekOrigin origin` as a parameter.

**`gpt` cross-check — Agree:** The mock is set up with the exact `origin` and `Verify`''d against it. The SUT just forwards arguments. A regression that always forwards `SeekOrigin.Begin` would pass whenever `fuzzy.Enum<SeekOrigin>()` happens to pick `Begin` — exactly the limited-set risk the instruction calls out. The neighboring `CanX` tests already use `[Theory]`/`[InlineData]`.

**`opus` cross-check — Disagree:** The rule emphasizes "assert on" and explicitly allows fuzzy `bool`/`enum` "when any value is needed". Here `origin` is a method input used identically in both `Setup` and `Verify`. If the SUT forwarded a different `SeekOrigin`, the mock would return `default(long) = 0` instead of the fuzzy `Int64` `expected`, and `Assert.Equal(expected, actual)` would fail for any of the three values. The `Verify` uses the same captured `origin`, so collision is impossible. Converting to `[Theory]` adds ceremony without improving fault detection; the same pattern is used in `Read`, `SetLength`, etc.

**`gemini` response — Insist:** A `Verify` on a mock *is* an assertion of behavior. If a regression hardcodes `SeekOrigin.Begin` in the call to the inner stream, the test passes ~33% of the time (when the fuzzy value happens to be `Begin`) and fails ~67% — the textbook flaky test the guideline warns against. The "any value is needed" allowance applies when the value is irrelevant to the path under test; here, argument forwarding *is* the behavior under test. A `[Theory]` covering all three values would deterministically fail on that regression.
