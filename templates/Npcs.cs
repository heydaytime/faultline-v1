using System.Collections.Generic;

public record Npcs(List<Npc> npcs);

public record Npc(
    string id,
    string displayName,
    List<string> role,
    List<string>? possibleLoveInterests,
    FixedFamily? fixedFamily
);

public record FixedFamily(
    string? father,
    string? mother,
    string? grandmother,
    string? grandfather,
    string? sister,
    string? brother,
    string? aunt,
    string? uncle
);
