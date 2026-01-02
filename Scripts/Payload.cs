using System.Text.Json.Serialization;

public class CanonPayload
{
    public string Model { get; set; } = "";

    private string _prompt = "";

    private static readonly string _prefix = """
{
  "town": {
    "name": "Ashfall",
    "type": "walled frontier town",
    "pitch": "A remote company-run mining town built to extract Ferosyl and turn it into machine-grade metal for profit.",
    "purpose": "Resource extraction and wealth generation for a distant corporate authority.",
    "safety_model": {
      "inside_walls": "Generally safe and orderly.",
      "outside_walls": "Monster-threat wilderness.",
      "night_rule": "Outside the walls at night is extremely dangerous."
    },
    "governance": {
      "controller": "A distant profit-driven company",
      "local_power": "Town law and resources prioritize productivity and stability."
    },
    "economy": {
      "primary_industry": "Mining",
      "key_resource": "Ferosyl",
      "key_resource_notes": "Ferosyl is a rare metal pulled from nearby mines and refined into machine-grade components. Most industrial machinery in and around Ashfall relies on Ferosyl parts to function and be repaired.",
      "employment": "Most residents work for the mines, refineries, machine shops, or mine-dependent services."
    },
    "tech_level": "Medieval society augmented by heavy industrial machinery built from Ferosyl-based metalwork."
  },
  "constraints": [
    "Ashfall is isolated and difficult to leave.",
    "The company ultimately controls the town's economy and major decisions.",
    "Ferosyl is the core mined metal used to build and repair most machinery.",
    "Monsters exist beyond the walls and are a constant threat.",
    "The town is safer than the outside, but life is not free from hardship or control."
  ]
}
""";

    public string Prompt
    {
        get { return _prefix + _prompt; }
        set { _prompt = value ?? ""; }
    }

    public bool Stream { get; set; } = false;

    public PayloadOptions Options { get; set; } = new();

    public class PayloadOptions
    {
        public double Temperature { get; set; }

        [JsonPropertyName("top_p")]
        public double TopP { get; set; }
        public int Seed { get; set; }
    }
}
