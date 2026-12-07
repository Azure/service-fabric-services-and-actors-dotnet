### ⚠️ `TestProxy` helper placement
*Originated by Opus; confirmed in cross-check by Gemini and GPT.*

`TestProxy` is declared at the bottom of the outer test class at [ActorProxyEventExtensionsTest.cs](test/Actors/Client/ActorProxyEventExtensionsTest.cs#L72-L75) but is only referenced by `UnsubscribeAsync.ThrowsArgumentExceptionWhenTEventDoesNotImplementIActorEvents` at [ActorProxyEventExtensionsTest.cs](test/Actors/Client/ActorProxyEventExtensionsTest.cs#L63).

[.github/instructions/test.instructions.md](.github/instructions/test.instructions.md): _"Place helpers applicable to a specific target in the respective nested class. Place helpers applicable to multiple targets in their first common base class."_

Move `TestProxy` inside `public sealed class UnsubscribeAsync`. Caveat (Opus, GPT): if the testability-limitation and parameter-field changes above cause `TestProxy` to be used by all three nested classes, keep it in the outer base class.

> Cross-check from Gemini: *Agree. `TestProxy` is defined at the bottom of the `ActorProxyEventExtensionsTest` base class, but it is only instantiated inside the `UnsubscribeAsync` nested class.*
>
> Cross-check from GPT: *Agree for the current file. If Finding C/A changes make `TestProxy` used by all three nested classes, then the correct placement would remain the outer common base class. For the current usage, moving it inside `UnsubscribeAsync` is correct.*

**Coder declined**: After parameter-field defaults were changed to `new TestProxy()`, `TestProxy` is now referenced by all three nested classes, matching the documented caveat to keep it in the outer base class.

