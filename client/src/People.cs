using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Someone who works on a station, from art/people.py. They breathe, shift their weight, look about, and turn their head to whoever comes near.</summary>
public partial class Person : Node3D
{
    Node3D _head = null!; Vector3 _at; float _ph, _yaw, _pitch, _t, _next, _idle; bool _asleep; Rng _r; public string Trade = "";
    /// <summary>What somebody with this job wears.</summary>
    public static string Wears(string job, string station) => job switch
    {
        "Dockhand" or "Porter" => "docker", "Berth clerk" or "Draughtsman" => "clerk", "Shipping agent" or "Clerk on a break" => "agent", "Broker" or "Ore buyer" or "Buyer with a clipboard" => "broker", "Security" or "Block warden" => "guard", "Dentist" => "medic", "Repairer" => "fitter", "Stallkeeper" or "Scrap sorter" => "hauler", "Shrine keeper" => "visitor", "Man asleep on his feet" => "sleeper", "Water carrier" => "grower", "Loan officer" => "banker", "Nurse" => "nurse", "Medic" => "medic",
        "Cook" or "Bartender" or "Tea keeper" => "cook", "Furnace hand" or "Caster" or "Charger" => "furnace", "Grower" or "Picker" or "Herbalist" or "Nurseryman" or "Seed keeper" => "grower", "Fitter" or "Plater" => "fitter", "Line foreman" => "foreman", "Painter" => "painter",
        "Drunk" or "Man asleep on his feet" => "sleeper", "Off-shift hauler" or "Furnace hand, off shift" => "hauler", "Visitor" => "visitor", _ => "traveller"
    };
    /// <summary>Everybody standing about in the stations now drawn: the crowd one hears is counted from them.</summary>
    public static readonly HashSet<Person> All = new();
    public override void _EnterTree() => All.Add(this); public override void _ExitTree() => All.Remove(this);
    public static Person Make(string trade, ulong seed, string job = "")
    {
        var p = new Person { Trade = trade, _r = new Rng(seed), _asleep = job.Contains("asleep") }; var m = Models.Make("man_" + trade, p); p._head = Models.Part(m, "head"); p._at = p._head.Position; p._ph = (float)p._r.Range(0, 20); float s = (float)p._r.Range(0.955, 1.03); p.Scale = new(s, s, s);
        return p;
    }
    /// <summary>eye is where the visitor's eyes are, in the same axes as this person's position. Null when nobody is about.</summary>
    public void Move(float dt, Vector3? eye)
    {
        _t += dt; float want = 0, tip = 0; bool see = false;
        if (eye is { } e && !_asleep) { var d = Transform.AffineInverse() * e - _at - new Vector3(0, 0.14f, 0); float far = d.Length(), a = Mathf.Atan2(-d.X, -d.Z); if (far < 3.6f && Mathf.Abs(a) < 1.9f) { see = true; want = Mathf.Clamp(a, -1.15f, 1.15f); tip = Mathf.Clamp(Mathf.Atan2(d.Y, new Vector2(d.X, d.Z).Length()), -0.45f, 0.3f); } }
        if (!see && !_asleep) { if (_t > _next) { _next = _t + (float)_r.Range(2.5, 8); _idle = _r.Chance(45) ? 0 : (float)_r.Range(-0.6, 0.6); } want = _idle; tip = _idle == 0 ? -0.06f : 0; }
        float k = 1 - Mathf.Exp(-dt * (see ? 5 : 2.2f)); _yaw += (want - _yaw) * k; _pitch += (tip - _pitch) * k; float b = Mathf.Sin(_t * 1.5f + _ph); _head.Rotation = new(_pitch + 0.008f * b + (_asleep ? 0.05f * Mathf.Sin(_t * 0.4f) : 0), _yaw, -_yaw * 0.06f); _head.Position = _at + new Vector3(0, 0.0025f * b, 0);
        var body = GetChild<Node3D>(0); body.Scale = new(1 + 0.004f * b, 1, 1 + 0.009f * b); body.Rotation = new(0, 0, (_asleep || Trade == "sleeper" ? 0.02f : 0.006f) * Mathf.Sin(_t * 0.45f + _ph * 2));
    }
}
