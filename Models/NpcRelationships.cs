using System.Collections.Generic;
using System.Text.Json.Serialization;

public class NpcRelationships
{
    [JsonPropertyName("relationships")]
    public List<Relationship> Relationships { get; set; } = new();
}

public class Relationship
{
    [JsonPropertyName("relationship_type")]
    public string RelationshipType { get; set; } = "";

    [JsonPropertyName("relationship_description")]
    public string RelationshipDescription { get; set; } = "";

    public string fromNpc { get; set; } = "";

    public string toNpc { get; set; } = "";

    public string RelationshipSummary
    {
        get
        {
            if (string.IsNullOrEmpty(RelationshipDescription))
                return string.Empty;

            return RelationshipDescription.Replace("A", fromNpc).Replace("B", toNpc);
        }
    }

    public string AIGeneratedRelationshipDescription { get; set; } = "NONE";

    public Relationship Clone()
    {
        return new Relationship
        {
            RelationshipType = this.RelationshipType,
            RelationshipDescription = this.RelationshipDescription,
            fromNpc = this.fromNpc,
            toNpc = this.toNpc,
            AIGeneratedRelationshipDescription = this.AIGeneratedRelationshipDescription,
        };
    }
}
