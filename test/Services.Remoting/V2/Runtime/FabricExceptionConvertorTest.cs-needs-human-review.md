### ❓ Needs Human Review — `GetInnerExceptions` missing method parameter field

> **Gemini (Insist)**: The rule says to "Create fields for method parameters in the nested test classes to help the reader understand the method parameters and their types." The field documents the SUT signature and provides a default happy-path argument; edge-case tests substituting their own inputs is the accepted pattern in this file. The sibling `TryConvertToServiceException` class already follows this pattern: its `originalException` field is only used by `ReturnsTrueAndBuildsServiceExceptionWhenExceptionTypeIsKnown`, while the other three tests pass their own local inputs. Adding `readonly Exception originalException = new FabricException(fuzzy.String(), new InvalidOperationException());` to `GetInnerExceptions` matches this convention.

> **Opus (Disagree)**: Each test in `GetInnerExceptions` needs a *different* exception input (one with InnerException, one without, plus explicit-bug cases with unique inputs). A field used only by one test isn''t a parameter field — it''s local state.

> **GPT (Agree with Gemini)**: The class should expose a default `originalException` field; type it as `Exception`, not `FabricException`.

A human should decide whether the parameter-field convention applies when only one happy-path test would reuse the field. The sibling `TryConvertToServiceException` precedent in the same file supports adding the field; semantic clarity weighs against it.
