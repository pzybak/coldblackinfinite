using Godot;
namespace ColdBlack.Client;

/// <summary>Every job a key, mouse button or controller button can do, and what does it now. Each job has up to two keyboard or mouse bindings and one controller button; a controller button can also need the pilot seat's look button held with it (a second layer). The player's changes are kept in the settings; everything else is the default.</summary>
public static class Binds
{
    public enum Ctx { Any, Foot, Seat }
    public sealed record Job(string Id, string Name, string Group, Ctx Ctx, string[] Keys, string Pad);
    const string F = "On foot", S = "Pilot seat", A = "Everywhere";
    /// <summary>Keys the game keeps for itself: they cannot be given to a job.</summary>
    public static readonly Key[] Kept = { Key.Escape, Key.F1, Key.Quoteleft, Key.F2 };
    public static readonly Job[] All =
    {
        new("forward", "Walk forward", F, Ctx.Foot, new[] { "W" }, ""), new("back", "Walk back", F, Ctx.Foot, new[] { "S" }, ""), new("left", "Step left", F, Ctx.Foot, new[] { "A" }, ""), new("right", "Step right", F, Ctx.Foot, new[] { "D" }, ""),
        new("jump", "Jump, or up in zero-g", F, Ctx.Foot, new[] { "Space" }, "A"), new("crouch", "Crouch, or down in zero-g", F, Ctx.Foot, new[] { "Ctrl" }, "B"), new("run", "Run, or brake in zero-g", F, Ctx.Foot, new[] { "Shift" }, "LeftStick"),
        new("use", "Use what you look at", F, Ctx.Foot, new[] { "F" }, "X"), new("fire", "Use what is in your hand", F, Ctx.Foot, new[] { "Mouse:Left" }, ""), new("alt", "Second action", F, Ctx.Foot, new[] { "C" }, ""),
        new("reload", "Reload", F, Ctx.Foot, new[] { "R" }, "Y"), new("suit", "Suit on or off", F, Ctx.Foot, new[] { "G" }, "RightStick"), new("boots", "Magnetic boots", F, Ctx.Foot, new[] { "X" }, "DpadDown"), new("lamp", "Lamp", F, Ctx.Foot, new[] { "L" }, "DpadUp"),
        new("rollleft", "Roll left in zero-g", F, Ctx.Foot, new[] { "Q" }, "LeftShoulder"), new("rollright", "Roll right in zero-g", F, Ctx.Foot, new[] { "E" }, "RightShoulder"),
        new("prev", "Previous thing in hand", F, Ctx.Foot, Array.Empty<string>(), "DpadLeft"), new("next", "Next thing in hand", F, Ctx.Foot, Array.Empty<string>(), "DpadRight"),
        new("slot1", "Quick slot 1", F, Ctx.Foot, new[] { "Key1" }, ""), new("slot2", "Quick slot 2", F, Ctx.Foot, new[] { "Key2" }, ""), new("slot3", "Quick slot 3", F, Ctx.Foot, new[] { "Key3" }, ""), new("slot4", "Quick slot 4", F, Ctx.Foot, new[] { "Key4" }, ""), new("slot5", "Quick slot 5", F, Ctx.Foot, new[] { "Key5" }, ""),
        new("slot6", "Quick slot 6", F, Ctx.Foot, new[] { "Key6" }, ""), new("slot7", "Quick slot 7", F, Ctx.Foot, new[] { "Key7" }, ""), new("slot8", "Quick slot 8", F, Ctx.Foot, new[] { "Key8" }, ""), new("slot9", "Quick slot 9", F, Ctx.Foot, new[] { "Key9" }, ""),

        new("throttleup", "Throttle up", S, Ctx.Seat, new[] { "W" }, ""), new("throttledown", "Throttle down", S, Ctx.Seat, new[] { "S" }, ""), new("yawleft", "Yaw left", S, Ctx.Seat, new[] { "A" }, ""), new("yawright", "Yaw right", S, Ctx.Seat, new[] { "D" }, ""),
        new("rollleft_s", "Roll left", S, Ctx.Seat, new[] { "Left" }, "LeftShoulder"), new("rollright_s", "Roll right", S, Ctx.Seat, new[] { "Right" }, "RightShoulder"), new("strafeleft", "Strafe left", S, Ctx.Seat, new[] { "Q" }, ""), new("straferight", "Strafe right", S, Ctx.Seat, new[] { "E" }, ""),
        new("up", "Thrust up", S, Ctx.Seat, new[] { "Space" }, "A"), new("down", "Thrust down", S, Ctx.Seat, new[] { "Ctrl" }, "B"), new("stop", "Zero throttle", S, Ctx.Seat, new[] { "X" }, "LeftStick"), new("cruise", "Supercruise", S, Ctx.Seat, new[] { "J" }, "RightStick"), new("jumpdrive", "Jump drive: charge, or stop charging", S, Ctx.Seat, new[] { "H" }, ""),
        new("look", "Look around (hold)", S, Ctx.Seat, new[] { "Alt", "Mouse:Right" }, "Y"), new("stand", "Leave the seat", S, Ctx.Seat, new[] { "F" }, "X"), new("map_s", "Map (pad, in the seat)", S, Ctx.Seat, new string[0], "DpadUp"), new("assist", "Flight assist", S, Ctx.Seat, new[] { "Z" }, "Y+DpadUp"),
        new("clearance", "Ask for clearance, hail a ship in distress, or answer a hail", S, Ctx.Seat, new[] { "C" }, "DpadLeft"), new("launch", "Launch", S, Ctx.Seat, new[] { "L" }, "DpadRight"), new("tow", "Call a tow", S, Ctx.Seat, new[] { "B" }, "Y+B"), new("gear", "Landing gear up or down", S, Ctx.Seat, new[] { "G" }, "Y+A"),
        new("guns", "Fire the guns (hold)", S, Ctx.Seat, new[] { "Mouse:Left" }, "Y+RightShoulder"), new("rockets", "Fire rockets (hold)", S, Ctx.Seat, new[] { "V" }, "Y+LeftShoulder"), new("lock", "Lock the ship nearest the nose, or let go", S, Ctx.Seat, new[] { "R" }, "Y+DpadRight"), new("turret", "Turrets: fire on the lock, or hold", S, Ctx.Seat, new[] { "T" }, ""),
        new("approach", "Autopilot: approach", S, Ctx.Seat, new[] { "Key1" }, "DpadDown"), new("dockauto", "Autopilot: dock", S, Ctx.Seat, new[] { "Key2" }, "Y+DpadDown"), new("holdauto", "Autopilot: hold", S, Ctx.Seat, new[] { "Key3" }, "Y+DpadLeft"), new("landauto", "Autopilot: set down on the ground", S, Ctx.Seat, new[] { "Key4" }, "Y+X"), new("jumpauto", "Autopilot: follow the jump course, filling up where it says", S, Ctx.Seat, new[] { "Key5" }, ""), new("followauto", "Autopilot: keep formation on the convoy's leader or a syndicate mate", S, Ctx.Seat, new[] { "Key6" }, ""), new("autooff", "Autopilot off", S, Ctx.Seat, new[] { "Key0" }, "Y+DpadRight"), new("trades", "Trade planning and work by radio", S, Ctx.Seat, new[] { "T" }, ""),

        new("pack", "Pack", A, Ctx.Any, new[] { "Tab" }, "Back"), new("map", "Map", A, Ctx.Any, new[] { "M" }, ""), new("stars", "Star chart", A, Ctx.Any, new[] { "N" }, ""), new("contracts", "Contracts", A, Ctx.Any, new[] { "K" }, "Y+Back"),
        new("chat", "Chat (with others)", A, Ctx.Any, new[] { "Enter" }, ""), new("players", "Players (with others)", A, Ctx.Any, new[] { "P" }, ""), new("syndicate", "Syndicate", A, Ctx.Any, new[] { "U" }, ""), new("synchat", "Syndicate channel (with others)", A, Ctx.Any, new[] { "Y" }, ""), new("note", "Playtest note", A, Ctx.Any, new[] { "F8" }, ""), new("mouse", "Let go of the mouse, or take it back", A, Ctx.Any, new[] { "F9" }, ""), new("save", "Quick save", A, Ctx.Any, new[] { "F5" }, ""), new("full", "Fullscreen", A, Ctx.Any, new[] { "F11" }, ""),
    };
    static readonly Dictionary<string, Job> ById = All.ToDictionary(j => j.Id);
    static Dictionary<string, string[]> _keys = new(); static Dictionary<string, string> _pad = new();
    public static Settings Set = new();

    /// <summary>Takes up the player's changes from the settings.</summary>
    public static void Load(Settings s)
    {
        Set = s; _keys = All.ToDictionary(j => j.Id, j => s.Keys.TryGetValue(j.Id, out var k) ? k.Split('|').Where(x => x != "").Take(2).ToArray() : j.Keys); _pad = All.ToDictionary(j => j.Id, j => s.Pads.TryGetValue(j.Id, out var p) ? p : j.Pad);
    }
    static void Keep() { Set.Keys = All.Where(j => !_keys[j.Id].SequenceEqual(j.Keys)).ToDictionary(j => j.Id, j => string.Join("|", _keys[j.Id])); Set.Pads = All.Where(j => _pad[j.Id] != j.Pad).ToDictionary(j => j.Id, j => _pad[j.Id]); }
    public static string[] KeysOf(string id) => _keys.TryGetValue(id, out var k) ? k : ById[id].Keys;
    public static string PadOf(string id) => _pad.TryGetValue(id, out var p) ? p : ById[id].Pad;
    public static Job Get(string id) => ById[id];

    // ---- reading
    static bool Down(string b) => b.StartsWith("Mouse:") ? Enum.TryParse<MouseButton>(b[6..], out var m) && Input.IsMouseButtonPressed(m) : Enum.TryParse<Key>(b, out var k) && (Input.IsPhysicalKeyPressed(k) || k == Key.Enter && Input.IsPhysicalKeyPressed(Key.KpEnter));
    /// <summary>The button that, held in the pilot seat, makes the controller's buttons do their second jobs.</summary>
    static JoyButton Layer => Btn(PadOf("look")).b; public static JoyButton LayerButton => Layer;
    static (JoyButton b, bool layer) Btn(string p) { bool l = p.StartsWith("Y+"); var n = l ? p[2..] : p; return (Enum.TryParse<JoyButton>(n, out var b) ? b : JoyButton.Invalid, l); }
    static bool PadDown(string id, bool seated)
    {
        var (b, l) = Btn(PadOf(id)); if (b == JoyButton.Invalid || !Input.IsJoyButtonPressed(Pad.Dev, b)) return false; if (!seated || id == "look") return !l;
        return l == (Layer != b && Input.IsJoyButtonPressed(Pad.Dev, Layer));
    }
    /// <summary>The job's keys, mouse buttons or controller button are held.</summary>
    public static bool Held(string id, bool seated = false) => KeysOf(id).Any(Down) || PadDown(id, seated);
    public static float Axis(string neg, string pos, bool seated = false) => (Held(pos, seated) ? 1 : 0) - (Held(neg, seated) ? 1 : 0);
    /// <summary>The jobs this key, mouse button or controller button press starts, where the player is.</summary>
    public static List<string> Hits(InputEvent e, Ctx c)
    {
        string? b = e switch { InputEventKey k => (k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode) is var kc && kc == Key.KpEnter ? "Enter" : kc.ToString(), InputEventMouseButton m => "Mouse:" + m.ButtonIndex, _ => null };
        var r = new List<string>();
        if (b != null) { foreach (var j in All) if ((j.Ctx == c || j.Ctx == Ctx.Any) && KeysOf(j.Id).Contains(b)) r.Add(j.Id); return r; }
        if (e is not InputEventJoypadButton jb) return r; bool layer = c == Ctx.Seat && jb.ButtonIndex != Layer && Input.IsJoyButtonPressed(Pad.Dev, Layer);
        foreach (var j in All) if ((j.Ctx == c || j.Ctx == Ctx.Any) && Btn(PadOf(j.Id)) is var (pb, pl) && pb == jb.ButtonIndex && (c != Ctx.Seat ? !pl : pl == layer)) r.Add(j.Id);
        return r;
    }

    // ---- naming
    /// <summary>A binding as the player would say it: W, SPACE, RIGHT MOUSE, 1.</summary>
    public static string Say(string b)
    {
        if (b == "") return ""; if (b.StartsWith("Mouse:")) return b[6..] switch { "Left" => "LEFT MOUSE", "Right" => "RIGHT MOUSE", "Middle" => "MIDDLE MOUSE", "Xbutton1" => "MOUSE 4", "Xbutton2" => "MOUSE 5", var x => "MOUSE " + x.ToUpperInvariant() };
        return Enum.TryParse<Key>(b, out var k) ? OS.GetKeycodeString(k).ToUpperInvariant() : b;
    }
    /// <summary>Jobs the controller's sticks and triggers do, which stay put.</summary>
    public static string? Fixed(string id) => id switch { "forward" or "back" or "left" or "right" or "rollleft_s" or "rollright_s" => "LEFT STICK", "yawleft" or "yawright" => "RIGHT STICK", "fire" or "throttleup" => Pad.Trig(true), "alt" or "throttledown" => Pad.Trig(false), _ => null };
    public static string SayPad(string p) { var (b, l) = Btn(p); return b == JoyButton.Invalid ? "" : (l ? Pad.Name(Layer) + "\u00a0+\u00a0" : "") + Pad.Name(b); }
    /// <summary>What to press for a job, on whatever the player used last.</summary>
    /// <summary>Text from the game with each {key:job} in it replaced by what presses that job now.</summary>
    public static string Fill(string s) => s.Contains("{key:") ? KeyRx.Replace(s, m => ById.ContainsKey(m.Groups[1].Value) ? Label(m.Groups[1].Value) : m.Value) : s;
    static readonly System.Text.RegularExpressions.Regex KeyRx = new(@"\{key:(\w+)\}");
    public static string Label(string id)
    {
        if (Pad.On && id == "map") id = "map_s";   /* the pad has one map button, in the seat */
        if (Pad.On) { if (id == "fire") return Pad.Trig(true); if (id == "alt") return Pad.Trig(false); var p = SayPad(PadOf(id)); if (p != "") return p; }
        var k = KeysOf(id); return k.Length > 0 ? Say(k[0]) : "(unbound)";
    }

    // ---- changing
    /// <summary>Gives a job a key or mouse button in one of its two places, or a controller button. Whatever else used it where both can happen takes the job's old binding in exchange. Returns what was exchanged, to say so.</summary>
    public static string Bind(string id, int slot, string to)
    {
        var j = ById[id]; string said = ""; bool Overlap(Job o) => o.Id != id && (o.Ctx == j.Ctx || o.Ctx == Ctx.Any || j.Ctx == Ctx.Any);
        if (slot == 2)
        {
            var old = PadOf(id); foreach (var o in All.Where(o => Overlap(o) && PadOf(o.Id) == to && to != "")) { _pad[o.Id] = old; said = $"It was on “{o.Name}”, which now has {(old == "" ? "nothing" : SayPad(old))}."; }
            _pad[id] = to;
        }
        else
        {
            var mine = KeysOf(id).ToList(); while (mine.Count <= slot) mine.Add(""); var old = mine[slot];
            foreach (var o in All.Where(o => Overlap(o) && KeysOf(o.Id).Contains(to) && to != "")) { var theirs = KeysOf(o.Id).ToList(); int i = theirs.IndexOf(to); if (old == "" || theirs.Contains(old)) theirs.RemoveAt(i); else theirs[i] = old; _keys[o.Id] = theirs.ToArray(); said = $"It was on “{o.Name}”, which now has {(old == "" || !theirs.Contains(old) ? KeysOf(o.Id).Length > 0 ? Say(KeysOf(o.Id)[0]) : "nothing" : Say(old))}."; }
            if (mine.Contains(to) && to != "") mine[mine.IndexOf(to)] = ""; mine[slot] = to; _keys[id] = mine.Where(x => x != "").Distinct().ToArray();
        }
        Keep(); return said;
    }
    public static void Reset() { Set.Keys.Clear(); Set.Pads.Clear(); Load(Set); }
}
