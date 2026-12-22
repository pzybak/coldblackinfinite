using System.Text.Json; using System.Text.Json.Nodes;
namespace ColdBlack.Sim;

/// <summary>Reads a save of any age. Each step turns one version into the next, so old saves keep working.</summary>
public static class SaveUpgrade
{
    public static SaveData Read(string json)
    {
        if (JsonNode.Parse(json) is not JsonObject d) throw new InvalidDataException("empty save"); int v = (int?)d["Version"] ?? 0;
        if (v < 1 || v > SaveData.Current) throw new InvalidDataException($"save version {v} is not supported");
        if (v < 2) Addresses(d); if (v < 3) Ledgers(d); d["Version"] = SaveData.Current;
        return d.Deserialize<SaveData>(World.Json) ?? throw new InvalidDataException("empty save");
    }

    /// <summary>2 to 3: the loan and the contracts belonged to the world. Now each player has their own.</summary>
    static void Ledgers(JsonObject d) { if ((d["Players"] as JsonArray)?.FirstOrDefault() is JsonObject p) { p["Loan"] = d["Debt"]?.DeepClone(); p["Jobs"] = d["Active"]?.DeepClone() ?? new JsonArray(); } d.Remove("Debt"); d.Remove("Active"); }

    /// <summary>1 to 2: places were "st0" and contracts were 12. Now both name their system: "home/st0", "home/c12". Ships ("ship1") belong to no system and keep their names.</summary>
    static void Addresses(JsonObject d)
    {
        static string Full(string id) => id == "" || id.StartsWith("ship") || id.Contains('/') ? id :   /* already in a system: another star's */ StarSystem.Home + "/" + id;
        static IEnumerable<JsonObject> Each(JsonNode? a) => (a as JsonArray)?.OfType<JsonObject>() ?? Enumerable.Empty<JsonObject>();
        static void Fix(JsonNode? o, params string[] fields) { if (o != null) foreach (var f in fields) if (o[f] is { } v) o[f] = Full((string)v!); }
        static void Keys(JsonObject d, string field) { if (d[field] is not JsonObject old) return; var n = new JsonObject(); foreach (var (k, v) in old) n[Full(k)] = v?.DeepClone(); d[field] = n; }
        static void Job(JsonObject c) { c["Id"] = c["Id"] is JsonValue v && v.TryGetValue<int>(out var n) ? Full("c" + n) : Full((string)c["Id"]!); Fix(c, "From", "To", "Site"); if (c["Stops"] is JsonArray st) for (int i = 0; i < st.Count; i++) st[i] = Full((string)st[i]!); }   /* faction jobs, ids and stops, only in saves made since: kept whole */

        foreach (var p in Each(d["Players"])) Fix(p, "Frame", "TermAt");
        foreach (var s in Each(d["Ships"])) Fix(s, "Target", "DockedAt");
        foreach (var w in Each(d["Wrecks"])) Fix(w, "Id");
        foreach (var x in Each(d["Drops"])) Fix(x, "Frame");
        foreach (var c in Each(d["Active"])) Job(c);
        foreach (var s in Each(d["Econ"]?["Stations"])) { Fix(s, "Id"); foreach (var c in Each(s["Board"])) Job(c); }
        foreach (var t in Each(d["Econ"]?["Traders"])) Fix(t, "From", "To");
        Fix(d["Debt"], "Station"); Keys(d, "Mined"); Keys(d, "Prices");
        if (d["Charted"] is JsonArray ch) d["Charted"] = new JsonArray(ch.Select(x => (JsonNode)Full((string)x!)).ToArray());
    }
}
