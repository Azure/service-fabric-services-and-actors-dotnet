#### ❓ Needs Human Review — `Methods` only checks names, not `Id`/`V1Id`
*(gpt original; opus Agree; gemini Disagree; gpt Insists after cross-check)*

**gpt (Insist):** `InterfaceDescription.GetMethodDescriptions` ([InterfaceDescription.cs#L85-L98](src/Services.Remoting/Description/InterfaceDescription.cs#L85-L98)) forwards `useCRCIdGeneration` into `MethodDescription.Create`. A regression that hard-coded `false`, inverted the flag, or passed the wrong value would leave [InterfaceDescriptionTest.cs#L64-L69](test/Services.Remoting/Description/InterfaceDescriptionTest.cs#L64-L69) green since names don't depend on CRC. Asserting `Id`/`V1Id` on the returned descriptions (for both CRC and non-CRC, via local instances or `[Theory]`) covers `InterfaceDescription`'s own forwarding behavior without re-testing `MethodDescription.Create`.

**gemini (Disagree):** Per test.instructions.md "Don't test what SUT doesn't do. Don't test the behavior of SUT's dependencies (other types), only that they are called." Verifying `Id`/`V1Id` tests `MethodDescription.Create`. Also violates "Test member initialization in the constructor test, not the member tests."

**opus (Agree):** The flag has an observable effect on each method's `Id`/`V1Id` through `InterfaceDescription`'s forwarding; current coverage misses the regression class. Could be expressed as constructor behavior rather than a `Methods` member test.

Human reviewer to decide whether asserting forwarded `Id`/`V1Id` constitutes testing the dependency or testing the SUT's contract.

#### ⚠️ Reflect effective visibility of `TestInterfaceDescription` constructor — remove `public` (UNRESOLVED)

[test/Services.Remoting/Description/InterfaceDescriptionTest.cs](test/Services.Remoting/Description/InterfaceDescriptionTest.cs#L175-L177)

Reviewer asked to remove `public` from the constructor (and explicitly rejected `internal`). Removing `public` makes the constructor implicitly `private`, which causes 13 CS0122 errors because the constructor is invoked from sibling nested classes (`Constructor : InterfaceDescriptionTest`). Private members of a nested type are not accessible to sibling nested types, only to the enclosing type itself.

The reviewer's options conflict:
1. Remove `public` → does not compile.
2. Use `internal` → compiles but explicitly rejected.
3. Keep `public` → effective accessibility is "the enclosing type and its nested types" (minimum needed) but `public` modifier overstates intent.

Human reviewer to decide which trade-off is acceptable.
