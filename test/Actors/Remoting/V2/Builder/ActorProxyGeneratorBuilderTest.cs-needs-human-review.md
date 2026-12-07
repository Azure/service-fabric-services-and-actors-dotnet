### ❓ Needs Human Review — Non-generic `Assert.IsType(Type, object)` (gpt; opus agrees, gemini disagrees)

[test/Actors/Remoting/V2/Builder/ActorProxyGeneratorBuilderTest.cs](test/Actors/Remoting/V2/Builder/ActorProxyGeneratorBuilderTest.cs#L37) uses:

```csharp
Assert.IsType(proxyActivatorType, result.Field<IProxyActivator>().Value);
```

[.github/instructions/test.instructions.md](.github/instructions/test.instructions.md) says: don't use `Assert.IsAssignableFrom<T>()` or `Assert.IsType<T>()`; compiler verification of inheritance is sufficient in most cases, and inherited APIs should be tested by casting instead. Suggested alternative:

```csharp
_ = (TestProxyActivator)result.Field<IProxyActivator>().Value;
```

**Cross-check — opus → Agree:** "The current code uses the non-generic `Assert.IsType(Type, object)` overload. While the rule literally names the generic forms, the rationale ('compiler verification … use type casting instead') targets the assertion pattern itself, not the syntactic overload. The non-generic call performs the same runtime type assertion and substitutes for the same pattern that the rule rejects."

**Cross-check — gemini → Disagree:** "The SUT method acts as a factory that dynamically instantiates an object based on the `proxyActivatorType` parameter using `Activator.CreateInstance`. The rule against `Assert.IsType<T>()` is designed to prevent redundant tests of compiler inheritance verification. However, in this case, the test is verifying that the dynamically created instance is *exactly* of the expected type passed to the factory. Changing this to a type cast `(TestProxyActivator)` would only test assignment compatibility (i.e. `IsAssignableFrom`), which is a weaker assertion that would hide a bug if the SUT were to instantiate a different derived type. The non-generic `Assert.IsType(Type, object)` perfectly matches the intent of asserting factory behavior based on a variable `Type`."

**Author response (gpt) → Insist:** "Gemini is right that this test is not merely checking inherited API access ... That makes this a better case than a plain inheritance assertion. But I still insist because the replacement cast is not weaker in this specific test. `proxyActivatorType` is always `typeof(TestProxyActivator)`, and `TestProxyActivator` is `sealed` in the same test. A cast therefore accepts only that exact runtime type, since no derived type can exist. It still fails if the SUT stores a different activator type, while avoiding the prohibited assertion pattern. The non-generic `Assert.IsType(Type, object)` is functionally the same style of runtime type assertion the rule is trying to keep out of tests, even if the rule names only the generic overloads. The strongest reason is not that non-generic `Assert.IsType` is literally named by the rule, but that in this case the cast-based assertion preserves the intended factory-behavior check while aligning with the repo's test style."

Human reviewer should decide whether the test rule's intent extends to the non-generic `Assert.IsType(Type, object)` overload, given that `TestProxyActivator` is `sealed` (so the cast form is equivalent in strength here).
