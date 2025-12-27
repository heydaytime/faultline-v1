using System.Collections.Generic;

public record Relation(
    List<string> a_hates_b,
    List<string> a_loves_b,
    List<string> a_fears_b,
    List<string> a_trusts_b
);
