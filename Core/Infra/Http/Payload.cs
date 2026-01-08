using System.Text.Json.Serialization;

public class CanonPayload
{
    public string Model { get; set; } = "";

    private string _prompt = "";

    private static readonly string _prefix = """
Ashfall is an isolated, company-controlled, walled mining town built to extract Ferosyl, a rare metal essential for the machine-grade parts that keep nearly all local heavy industry running. Daily life is medieval in culture but propped up by rugged Ferosyl machinery; most people work the mines, refineries, shops, or mine-dependent services. Inside the walls is orderly but harsh and tightly managed for productivity; outside is monster-filled wilderness, and nights beyond the walls are lethal.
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
