using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>What a hull looks like beyond its deck plan: the models of the rooms it does not share with the Kestrel, their lamps and posters, and its outside: hull, legs, lights, engines, where its name is painted. The Kestrel's modules (flight deck, life support, airlock, workshop, engine room) bring their own models and fittings, moved by StructureDef.Graft.</summary>
public sealed class ShipLook
{
    public string Hull = "hull", Gear = "gear";
    /// <summary>A model for each of the hull's own rooms, by room; modules taken from the Kestrel are not listed.</summary>
    public Dictionary<int, string> Rooms = new();
    /// <summary>Kestrel modules this hull dresses its own way, by Kestrel room: the same fittings in the same places, with its own paint, floor and extras round them.</summary>
    public Dictionary<int, string> Modules = new();
    /// <summary>What the hull's door models are called before "door100" and "door120": each hull paints its doors its own colour.</summary>
    public string Door = "";
    /// <summary>Ceiling lamps in the hull's own rooms: room, position, tube length, along z, energy, range.</summary>
    public (int room, Vector3 p, float len, bool alongZ, float e, float range)[] Lamps = Array.Empty<(int, Vector3, float, bool, float, float)>();
    /// <summary>Things hung on the walls of its own rooms: room, picture, position, turn, width, height.</summary>
    public (int room, Func<Texture2D> tex, Vector3 p, float yaw, float w, float h)[] Hangs = Array.Empty<(int, Func<Texture2D>, Vector3, float, float, float)>();
    /// <summary>Red and green lights, port first.</summary>
    public Vector3[] Nav = { new(-5.55f, 1.1f, 5.2f), new(5.55f, 1.1f, 5.2f) };
    /// <summary>Main engines: the mouth of each and the flame's radius.</summary>
    public (Vector3 at, float r)[] Burners = { (new(-4.5f, 1.1f, 13.7f), 0.78f), (new(4.5f, 1.1f, 13.7f), 0.78f) };
    /// <summary>The painted name: distance out, height, where along the starboard and port flanks, width.</summary>
    public float NameX = 2.925f, NameY = 1.71f, NameZs = -3.5f, NameZp = 2.9f, NameW = 3.3f;
    /// <summary>The yard's mark on each flank: distance out, height, along, width.</summary>
    public Vector3 Mark = new(5.535f, 1.1f, 8.7f); public float MarkW = 0.9f;

    static readonly float H = 2.407f, Pi = Mathf.Pi;
    public static readonly ShipLook Kestrel = new();
    public static readonly ShipLook Merlin = new()
    {
        Hull = "merlin_hull", Gear = "merlin_gear", Rooms = { [1] = "merlin_cabin", [5] = "merlin_hold" }, Door = "merlin_", Modules = { [0] = "merlin_cockpit", [3] = "merlin_life", [4] = "merlin_airlock", [6] = "merlin_engineering" },
        Lamps = new[] { (1, new Vector3(0, H, -2.9f), 1.0f, true, 1.5f, 4.5f), (1, new Vector3(0, H, -0.3f), 1.0f, true, 1.4f, 4.5f), (1, new Vector3(0, H, 2.1f), 1.0f, true, 1.3f, 4f), (5, new Vector3(0, H, 8.2f), 1.2f, true, 1.49f, 5f), (5, new Vector3(0, H, 9.8f), 1.0f, true, 1.22f, 4.5f) },
        Hangs = new (int, Func<Texture2D>, Vector3, float, float, float)[] { (1, () => Art.Poster(7), new(1.174f, 1.45f, 1.9f), -Pi / 2, 0.55f, 0.825f), (5, () => Art.Logo("Orecore Extraction"), new(0, 2.275f, 10.584f), Pi, 0.86f, 0.205f), (5, () => Art.Poster(2), new(1.742f, 1.35f, 9.3f), -Pi / 2, 0.6f, 0.9f) },
        Nav = new[] { new Vector3(-3.45f, 2.1f, 1.4f), new Vector3(3.45f, 2.1f, 1.4f) },
        Burners = new[] { (new Vector3(-1.2f, 0.5f, 12.3f), 0.45f), (new Vector3(1.2f, 0.5f, 12.3f), 0.45f), (new Vector3(0, 2.1f, 12.3f), 0.38f) },
        NameX = 2.335f, NameY = 1.25f, NameZs = 9.35f, NameZp = 9.35f, NameW = 2.8f, Mark = new(3.435f, 1.5f, 2.1f),
    };
    public static readonly ShipLook Pelican = new()
    {
        Hull = "pelican_hull", Gear = "pelican_gear", Rooms = { [1] = "pelican_quarters", [2] = "pelican_mess", [7] = "pelican_hold" }, Door = "pelican_", Modules = { [0] = "pelican_cockpit", [3] = "pelican_life", [4] = "pelican_airlock", [5] = "pelican_workshop", [6] = "pelican_engineering" },
        Lamps = new[] { (1, new Vector3(0, H, -7.6f), 1.3f, true, 1.6f, 5.5f), (1, new Vector3(0, H, -5.0f), 1.3f, true, 1.5f, 5.5f), (2, new Vector3(0, H, -2.3f), 1.2f, true, 1.5f, 4.5f), (2, new Vector3(0, H, -0.6f), 1.2f, true, 1.4f, 4.5f), (2, new Vector3(0, H, 2.0f), 0.9f, true, 1.2f, 4f),
            (7, new Vector3(-1.8f, H, 8.4f), 1.2f, true, 1.4f, 5.5f), (7, new Vector3(1.8f, H, 8.4f), 1.2f, true, 1.4f, 5.5f), (7, new Vector3(-1.8f, H, 10.8f), 1.2f, true, 1.3f, 5.5f), (7, new Vector3(1.8f, H, 10.8f), 1.2f, true, 1.3f, 5.5f), (7, new Vector3(-1.8f, H, 13.2f), 1.2f, true, 1.2f, 5.5f), (7, new Vector3(1.8f, H, 13.2f), 1.2f, true, 1.2f, 5.5f) },
        Hangs = new (int, Func<Texture2D>, Vector3, float, float, float)[] { (2, () => Art.Poster(1), new(-1.836f, 1.45f, -0.25f), Pi / 2, 0.42f, 0.63f), (2, () => Art.Poster(7), new(-1.836f, 1.45f, -0.95f), Pi / 2, 0.42f, 0.63f), (1, () => Art.Poster(2), new(1.25f, 1.5f, -8.384f), 0, 0.55f, 0.825f),
            (7, () => Art.Logo("Orecore Extraction"), new(0, 2.275f, 14.384f), Pi, 1.2f, 0.287f), (7, () => Art.Poster(1), new(3.542f, 1.35f, 10.8f), -Pi / 2, 0.8f, 1.2f), (7, () => Art.Caution("HEAVY LIFT", "Nobody under a load. Nobody.", "warn"), new(-3.536f, 1.55f, 9.0f), Pi / 2, 0.36f, 0.2f) },
        Nav = new[] { new Vector3(-5.75f, 1.95f, 11.0f), new Vector3(5.75f, 1.95f, 11.0f) },
        Burners = new[] { (new Vector3(-5.2f, 1.4f, 14.4f), 0.43f), (new Vector3(-5.2f, 2.5f, 14.4f), 0.43f), (new Vector3(5.2f, 1.4f, 14.4f), 0.43f), (new Vector3(5.2f, 2.5f, 14.4f), 0.43f) },
        NameX = 4.135f, NameY = 1.45f, NameZs = 6.2f, NameZp = 6.2f, NameW = 5.0f, Mark = new(2.935f, 1.4f, -7.2f),
    };
    public static ShipLook Of(string model) => model switch { "merlin" => Merlin, "pelican" => Pelican, _ => Kestrel };
}
