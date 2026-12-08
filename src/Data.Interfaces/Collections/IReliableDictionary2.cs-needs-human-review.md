#### ⚠️ F2 — XML comment lines exceed the 120-column limit

**Author (gemini):** coding.instructions.md requires wrapping text lines at the first word boundary after column 120. Several XML comment lines are too long, including the ActiveSecondary example line, the TransactionFaultedException line, and the InvalidOperationException line. Break these lines to fit within the limit.

**Cross-check — gpt (Agree):** The codified 120-col rule in [coding.instructions.md](.github/instructions/coding.instructions.md#L36) applies; exact measurement showed several overlong comment lines.

**Cross-check — opus (Abstain):** The cited lines do exceed 120, but there is a genuine unresolved conflict: (1) the repo's established convention keeps each <exception> on a single line, including in the base interface where lines also far exceed 120; coding.instructions.md itself notes "Typical lines will be longer," signaling a soft target for doc prose. (2) The user asked to avoid contradicting previously-addressed changes and code style changes are out of scope. (3) Wrapping only this file would make it inconsistent with its base interface. (4) One flagged line (the ActiveSecondary example) is an unchanged context line, and "don't reformat the surrounding code" argues against touching it. No decisive basis to say the change improves the code. **Abstain.**

> Synthesis note: F2 received one Agree and one Abstain (no Disagree), so it remains as authored. But given the request explicitly scopes out "code style changes," and opus's reservations about contradicting an in-change decision and base-interface consistency, this finding is the primary item warranting human judgment before acting.

**Human decision:** _Pending._ The user's request explicitly scopes out code-style changes, and line wrapping at column 120 is a code-style rule. Awaiting human direction on whether to wrap these lines despite the scope exclusion and base-interface inconsistency.
