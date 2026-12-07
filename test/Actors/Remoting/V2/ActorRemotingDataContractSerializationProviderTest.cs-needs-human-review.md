#### Stronger xUnit assertions — replace downcasts with `Assert.IsType<T>` *(gemini + opus)*

The reviewer suggested replacing hard downcasts (`(T)x`) in
`test/Actors/Remoting/V2/ActorRemotingDataContractSerializationProviderTest.cs`
with `Assert.IsType<T>(...)` for stronger xUnit failures.

Iterator note: this finding contradicts
[test.instructions.md](.github/instructions/test.instructions.md) Special Cases:

> Don't use `Assert.IsAssignableFrom<T>()` or `Assert.IsType<T>()`. Compiler
> verification of inheritance is sufficient in most cases; it shouldn't be tested
> separately. To test SUT's inherited APIs, use type casting instead.

It also contradicts a previously addressed finding (commit `3ab1b98a`) that
replaced `Assert.IsType<T>` with casts on this file. Reverted; deferring to
human reviewer.
