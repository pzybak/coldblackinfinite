using System.Text.Json; using System.Text.Json.Nodes;
namespace ColdBlack.Sim;

/// <summary>Reads a save of any age. Each step turns one version into the next, so old saves keep working.</summary>
public static class SaveUpgrade
{
    public static SaveData Read(string json)
    {
        if (JsonNode.Parse(json) is not JsonObject d) throw new InvalidDataException("empty save"); int v = (int?)d["Version"] ?? 0;
        if (v < 1 || v > SaveData.Current) throw new InvalidDataException($"save version {v} is not supported");
        if (v < 2) Addresses(d); if (v < 3) Ledgers(d); if (v < 4) Owners(d); if (v < 5) Records(d); if (v < 6) Badges(d); if (v < 7) Looks(d); d["Version"] = SaveData.Current;
        return d.Deserialize<SaveData>(World.Json) ?? throw new InvalidDataException("empty save");
    }

    /// <summary>6 to 7: players have a look. Whoever is in an old save gets the one a new player of their id would (<see cref="Styles.First"/>). What they own, their outfits and their counts start empty.</summary>
    static void Looks(JsonObject d)
    {
        ulong seed = (ulong?)d["Seed"] ?? 0; foreach (var p in (d["Players"] as JsonArray)?.OfType<JsonObject>() ?? Enumerable.Empty<JsonObject>()) p["Style"] = JsonSerializer.SerializeToNode(Styles.First(seed, (string?)p["Id"] ?? ""), World.Json);
    }

    /// <summary>5 to 6: syndicates have an emblem, and the owner's settings say who may change it. An old syndicate gets the emblem a new one of its name would (<see cref="Emblems.Default"/>), changed by the owner only.
    /// Players' stored parts and ships' ferries are new and start empty.</summary>
    static void Badges(JsonObject d)
    {
        foreach (var y in (d["Syndicates"] as JsonArray)?.OfType<JsonObject>() ?? Enumerable.Empty<JsonObject>())
        {
            y["Emblem"] = JsonSerializer.SerializeToNode(Emblems.Default((string?)y["Name"] ?? ""), World.Json); if (y["Levels"] is JsonObject l && l["emblem"] == null) l["emblem"] = Level.Owner;
        }
    }

    /// <summary>4 to 5: players have a credit record and loans count their own missed payments. A starter loan already paid off counts as one loan paid off cleanly (how it was paid is not kept); payments behind now count as missed on the loan and on the record.</summary>
    static void Records(JsonObject d)
    {
        foreach (var p in (d["Players"] as JsonArray)?.OfType<JsonObject>() ?? Enumerable.Empty<JsonObject>())
        {
            var l = p["Loan"] as JsonObject; bool paid = l?["Released"] is JsonValue r && r.TryGetValue<double>(out var at) && at >= 0; int missed = l?["Missed"] is JsonValue m && m.TryGetValue<int>(out var n) ? n : 0;
            p["Record"] = new JsonObject { ["Paid"] = paid ? 1 : 0, ["Clean"] = paid ? 1 : 0, ["Missed"] = missed, ["Fled"] = 0 }; if (l != null) { l["Late"] = missed; l["Ship"] = ""; }
        }
    }

    /// <summary>3 to 4: syndicates had ranks (member 0, officer 1, founder 2). Now an owner and roles: the founder is the owner, an officer a plain member (inviting, all an officer did beyond a member that is not the owner's, is every member's by default).
    /// Ships kept one split of their shares; now the split in force for the trip is kept apart from the one the owner has set, and an old save's is in force as it was. Bases and extractors stay their players'.</summary>
    static void Owners(JsonObject d)
    {
        foreach (var y in (d["Syndicates"] as JsonArray)?.OfType<JsonObject>() ?? Enumerable.Empty<JsonObject>())
        {
            var ms = (y["Members"] as JsonArray)?.OfType<JsonObject>().ToList() ?? new(); var top = ms.OrderByDescending(m => (int?)m["Rank"] ?? 0).ThenBy(m => (double?)m["Since"] ?? 0).FirstOrDefault();
            y["Owner"] = top?["Id"]?.DeepClone() ?? ""; foreach (var m in ms) { m.Remove("Rank"); m["Roles"] = new JsonArray(); }
        }
        foreach (var s in (d["Ships"] as JsonArray)?.OfType<JsonObject>() ?? Enumerable.Empty<JsonObject>()) s["Split"] = s["Shares"]?.DeepClone() ?? new JsonObject();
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
