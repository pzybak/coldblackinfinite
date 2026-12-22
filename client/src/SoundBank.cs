using Godot;
namespace ColdBlack.Client;

/// <summary>The recorded sounds: a name, its files in client/sounds (several for variation, one picked at random each time), a base volume, a pitch range, and whether it loops.
/// Synth names the sound made in code that stands in while the files are missing, so nothing goes silent. Where every file came from is in licences/SOUNDS.md; tools/sounds.py builds them.</summary>
public static class SoundBank
{
    public record Entry(string[] Files, float Vol = 1, float Lo = 0.96f, float Hi = 1.04f, bool Loop = false, string? Synth = null);
    static string[] V(string n, int k) => Enumerable.Range(0, k).Select(i => $"{n}_{i}").ToArray(); static string[] F(string n) => new[] { n };
    public static readonly Dictionary<string, Entry> All = new()
    {
        // the ship: one-shots
        ["door"] = new(V("door", 3), 0.7f, 0.93f, 1.07f, Synth: "door"), ["breaker_on"] = new(F("breaker_on"), 0.8f, 0.95f, 1.05f, Synth: "trip"), ["breaker_off"] = new(F("breaker_off"), 0.8f, 0.95f, 1.05f, Synth: "trip"),
        ["clunk"] = new(V("clunk", 5), 0.75f, 0.9f, 1.06f, Synth: "clunk"), ["knock"] = new(V("knock", 5), 0.6f, 0.55f, 0.8f, Synth: "thud"), ["creak"] = new(V("creak", 3), 0.5f, 0.6f, 0.85f),
        ["step"] = new(V("step", 10), 0.25f, 0.9f, 1.08f), ["switch"] = new(V("switch", 4), 0.7f, 0.94f, 1.06f, Synth: "click"), ["click"] = new(V("click", 4), 0.45f, 0.95f, 1.05f, Synth: "click"),
        // the ship: loops, each at its machine
        ["alarm"] = new(F("alarm"), 0.45f, 1, 1, true, "alarm"), ["vent"] = new(F("vent"), 1, 1, 1, true, "vent"), ["fan"] = new(F("fan"), 1, 1, 1, true), ["reactor"] = new(F("reactor"), 1, 1, 1, true),
        ["grav"] = new(F("grav"), 1, 1, 1, true), ["recycler"] = new(F("recycler"), 1, 1, 1, true), ["heater"] = new(F("heater"), 1, 1, 1, true), ["drive"] = new(F("drive"), 1, 1, 1, true), ["pump"] = new(F("pump"), 1, 1, 1, true),
        // air let go: a breach, the airlock; the radio's squelch at each end of a line; a ship hitting something
        ["hiss"] = new(F("hiss"), 0.9f, 1, 1, true, "hiss"), ["squelch"] = new(V("squelch", 3), 0.5f, 0.95f, 1.05f, Synth: "squelch"), ["crash"] = new(V("crash", 3), 1, 0.85f, 1.05f, Synth: "crash"),
        // flight: the drive and the thrusters through the frame, other ships' engines, supercruise, the pad's clamps and the bay lift
        ["thrust"] = new(F("thrust"), 1, 1, 1, true, "engine"), ["rcs"] = new(V("rcs", 3), 0.8f, 0.85f, 1.15f, Synth: "thud"), ["engine"] = new(F("engine"), 0.8f, 1, 1, true, "engine"), ["warp"] = new(F("warp"), 1.2f, 1, 1, true, "warp"),
        ["clamp"] = new(V("clamp", 2), 0.9f, 0.92f, 1.04f, Synth: "clunk"), ["unclamp"] = new(F("unclamp"), 0.8f, 0.95f, 1.05f, Synth: "clunk"), ["lift"] = new(F("lift"), 1, 1, 1, true),
        // the pistol, recorded: the shot close by and from further off; the slide, the punch through the hands and the cases stay synthesised
        // stations: the hall's air and machinery, and people talking
        ["station"] = new(F("station"), 1, 1, 1, true, "station"), ["crowd"] = new(F("crowd"), 1, 1, 1, true), ["street"] = new(F("crowd"), 1, 1, 1, true), ["rover_motor"] = new(F("rover_motor"), 1, 1, 1, true), ["rover_roll"] = new(F("rover_roll"), 1, 1, 1, true),
        ["pistol"] = new(V("pistol", 3), 1, 0.96f, 1.04f), ["pistol_far"] = new(V("pistol_far", 2), 1, 0.94f, 1.04f),
        // the jump drive: the jump itself through the frame, and dropping out at the other star (its spool and the transit are synthesised, in SfxMachines.cs)
        ["jump"] = new(F("jump"), 1, 0.95f, 1.03f, Synth: "boom"), ["dropout"] = new(F("dropout"), 1, 0.94f, 1.04f, Synth: "thud"),
        // base machines, each at its module (BaseSound.cs): the ice drill's auger, an extractor on the ground, the melter, the electrolyser, the refinery, a silo's conveyors
        ["auger"] = new(F("auger"), 1, 1, 1, true, "drill"), ["extractor"] = new(F("extractor"), 1, 1, 1, true, "drill"), ["melter"] = new(F("melter"), 1, 1, 1, true), ["electrolyser"] = new(F("electrolyser"), 1, 1, 1, true),
        ["refinery"] = new(F("refinery"), 1, 1, 1, true), ["conveyor"] = new(F("conveyor"), 1, 1, 1, true),
    };
    /// <summary>Loads a file: imported by Godot when it can be, straight from disk when the project has not been imported yet.</summary>
    public static AudioStream? Load(string name, bool loop)
    {
        string p = $"res://sounds/{name}.ogg"; AudioStream? s = ResourceLoader.Exists(p) ? GD.Load<AudioStream>(p) : Godot.FileAccess.FileExists(p) ? AudioStreamOggVorbis.LoadFromFile(ProjectSettings.GlobalizePath(p)) : null;
        if (s is AudioStreamOggVorbis o) o.Loop = loop; return s;
    }
}
