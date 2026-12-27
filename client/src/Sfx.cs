using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Plays every sound. Recorded ones come from client/sounds through <see cref="SoundBank"/>; any sound without a file is synthesised here at startup from noise and oscillators.
/// Sounds that come from a place in a ship are played there (<see cref="At"/>, <see cref="Spot"/>), and <see cref="ShipSound"/> decides how much of them reaches the listener through the air and the doors.</summary>
public partial class Sfx : Node
{
    const int SR = 22050; readonly Dictionary<string, AudioStreamWav> _w = new(); readonly Dictionary<string, AudioStreamPlayer> _loops = new(); readonly List<AudioStreamPlayer> _pool = new(); int _next; AudioEffectLowPassFilter _lp = new() { CutoffHz = 20000 }; readonly Random _r = new(3); readonly Dictionary<string, AudioStream[]> _files = new(); readonly HashSet<AudioStreamPlayer3D> _3d = new(); bool _held;
    AudioStreamWav Make(double sec, Func<double, int, double> f, bool loop = false, int SR = SR)
    {
        int n = (int)(sec * SR); var s = new double[n]; for (int i = 0; i < n; i++) s[i] = f(i / (double)SR, i); if (loop) { int x = n / 8; for (int i = 0; i < x; i++) { double k = i / (double)x; s[i] = s[i] * k + s[n - x + i] * (1 - k); } n -= x; }
        var b = new byte[n * 2]; for (int i = 0; i < n; i++) { short v = (short)(Math.Clamp(s[i], -1, 1) * 32000); b[i * 2] = (byte)v; b[i * 2 + 1] = (byte)(v >> 8); } return new AudioStreamWav { Data = b, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = SR, LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled, LoopEnd = n };
    }
    double N() => _r.NextDouble() * 2 - 1; Func<double, double> Low(double hz, int SR = SR) { double y = 0, a = 1 - Math.Exp(-2 * Math.PI * hz / SR); return x => y += a * (x - y); } static double Sin(double f, double t) => Math.Sin(2 * Math.PI * f * t); static double Ex(double t, double k) => Math.Exp(-t * k);
    public override void _Ready()
    {
        int bus = AudioServer.BusCount; AudioServer.AddBus(); AudioServer.SetBusName(bus, "World"); AudioServer.AddBusEffect(bus, _lp); AudioServer.AddBusEffect(bus, _room);
        var l1 = Low(120); var l2 = Low(700); var l3 = Low(90); var l4 = Low(2600); var l5 = Low(300); var l6 = Low(500); var l7 = Low(900); var l8 = Low(160); var l9 = Low(1200); var l10 = Low(400);
        _w["hum"] = Make(6, (t, i) => Sin(50, t) * 0.08 + Sin(100, t) * 0.03 + l1(N()) * 0.6, true); _w["vent"] = Make(4, (t, i) => l2(N()) * 0.35, true); _w["engine"] = Make(4, (t, i) => l3(N()) * 2.2 + l5(N()) * 0.35 + Sin(38, t) * 0.25, true); _w["hiss"] = Make(3, (t, i) => (N() - l4(N())) * 0.16, true); _w["fire"] = Make(4, (t, i) => l6(N()) * 0.6 + (_r.NextDouble() > 0.9994 ? N() : 0), true); _w["warp"] = Make(4, (t, i) => Sin(62, t) * 0.2 + Sin(93.5, t) * 0.14 + Sin(124.25, t) * 0.1 * (1 + Sin(1.5, t)) + l8(N()) * 0.9, true); _w["station"] = Make(8, (t, i) => l5(N()) * 0.5 + l1(N()) * 0.3, true); _w["breath"] = Make(4, (t, i) => { double p = t % 4; double e = p < 1.4 ? Math.Sin(p / 1.4 * Math.PI) : p > 1.8 && p < 3.5 ? Math.Sin((p - 1.8) / 1.7 * Math.PI) * 0.7 : 0; return l9(N()) * e * 0.45; }, true); _w["drill"] = Make(1.6, (t, i) => Math.Sign(Sin(94, t)) * 0.16 + l10(N()) * 0.7 + Sin(188, t) * 0.12, true); { var t1 = Low(5200); double cr0 = 0; _w["torch"] = Make(2.4, (t, i) => { if (_r.NextDouble() > 0.9985) cr0 = 1; cr0 *= 0.994; return (N() - t1(N()) * 0.8) * 0.15 + l7(N()) * 0.35 + N() * cr0 * 0.35; }, true); }
        { var wa = Low(420); var wb = Low(420); var wc = Low(70); _w["wind"] = Make(9, (t, i) => { double x = wb(wa(N())); return (x - wc(x)) * 2.6 * (0.75 + 0.25 * Math.Sin(2 * Math.PI * t / 4.1) * Math.Sin(2 * Math.PI * t / 2.7)); }, true); }   /* low and soft: no hiss in it */
        _w["jet"] = Make(2, (t, i) => l7(N()) * 0.6, true);
        // the radio: a squelch at each end of a transmission, and between them static and a murmur with the rhythm of speech, too thin to make out
        var r1 = Low(2400); var r2 = Low(420); var r3 = Low(3000); var r4 = Low(700);
        _w["squelch"] = Make(0.2, (t, i) => (r1(N()) - r2(N())) * (t < 0.13 ? 1.4 : 0) * Ex(t, 6) + Sin(1250, t) * Ex(t, 45) * 0.12);
        _w["static"] = Make(3, (t, i) => (r3(N()) - r4(N())) * 0.22 * (0.8 + 0.2 * Math.Sin(2 * Math.PI * 0.9 * t)), true);
        var m1 = Low(1100); var m2 = Low(260); _w["murmur"] = Make(4.8, (t, i) => { double syl = Math.Max(0, Math.Sin(2 * Math.PI * (4.1 * t + 0.4 * Math.Sin(2 * Math.PI * 0.53 * t)))), word = Math.Max(0, Math.Sin(2 * Math.PI * 0.83 * t) + 0.55); double env = Math.Pow(syl, 1.6) * Math.Min(1, word); double f0 = 128 + 18 * Math.Sin(2 * Math.PI * 0.37 * t); return ((m1(N()) - m2(N())) * 0.9 + Math.Sign(Sin(f0, t)) * 0.05 + Sin(f0 * 3, t) * 0.08) * env; }, true);
        _w["alarm"] = Make(1.6, (t, i) => t < 0.35 ? Math.Sign(Sin(440, t)) * 0.12 : t is > 0.45 and < 0.8 ? Math.Sign(Sin(330, t)) * 0.12 : 0, true); _w["charge"] = Make(5, (t, i) => Math.Sin(2 * Math.PI * (70 * t + 22 * t * t)) * 0.2 * Math.Min(1, t) + Math.Sin(2 * Math.PI * (140 * t + 44 * t * t)) * 0.06);
        _w["clunk"] = Make(0.3, (t, i) => Sin(112, t) * Ex(t, 22) * 0.7 + N() * Ex(t, 90) * 0.5 + Sin(620, t) * Ex(t, 40) * 0.15); _w["trip"] = Make(0.4, (t, i) => N() * Ex(t, 60) * 0.8 + Sin(90, t) * Ex(t, 14) * 0.6); _w["click"] = Make(0.05, (t, i) => N() * Ex(t, 160) * 0.5 + Sin(1900, t) * Ex(t, 140) * 0.2); _w["key"] = Make(0.05, (t, i) => N() * Ex(t, 190) * 0.4); var d1 = Low(1500); _w["door"] = Make(0.55, (t, i) => d1(N()) * Math.Sin(Math.Min(1, t / 0.45) * Math.PI) * 0.6 + (t > 0.42 ? Sin(95, t) * Ex(t - 0.42, 30) * 0.7 : 0)); _w["pick"] = Make(0.14, (t, i) => Sin(520 + 500 * t, t) * Ex(t, 26) * 0.3 + N() * Ex(t, 120) * 0.3); _w["cash"] = Make(0.3, (t, i) => (Sin(880, t) * Ex(t, 16) + (t > 0.09 ? Sin(1318, t) * Ex(t - 0.09, 12) : 0)) * 0.22); _w["msg"] = Make(0.16, (t, i) => Sin(t < 0.07 ? 660 : 880, t) * 0.12 * Math.Min(1, (0.16 - t) * 30)); _w["deny"] = Make(0.2, (t, i) => Math.Sign(Sin(150, t)) * 0.1 * Ex(t, 6)); var cr = Low(260); _w["crash"] = Make(1.3, (t, i) => cr(N()) * Ex(t, 4) * 3 + Sin(47, t) * Ex(t, 5) * 0.7 + N() * Ex(t, 25) * 0.5); var bo = Low(140); _w["boom"] = Make(3, (t, i) => bo(N()) * Ex(t, 1.3) * 5 + N() * Ex(t, 8) * 0.6); var hh = Low(600); _w["hurt"] = Make(0.35, (t, i) => hh(N()) * Ex(t, 14) * 1.6 + Sin(70, t) * Ex(t, 14) * 0.6);
        var g1 = Low(3200); var g2 = Low(240); var g3 = Low(180); _w["shot"] = Make(1.1, (t, i) => N() * Ex(t, 70) * 1.3 + g1(N()) * Ex(t, 20) * 1.1 + g2(N()) * Ex(t, 5) * 2.4 + Sin(62, t) * Ex(t, 10) * 0.8);
        _w["hitmark"] = Make(0.09, (t, i) => (N() * Ex(t, 170) * 0.5 + Sin(1650, t) * Ex(t, 75) * 0.45 + Sin(2480, t) * Ex(t, 95) * 0.25) * Math.Min(1, t * 2500)); _w["hitdown"] = Make(0.26, (t, i) => N() * Ex(t, 150) * 0.45 + Sin(820, t) * Ex(t, 26) * 0.5 + (t > 0.07 ? Sin(550, t) * Ex(t - 0.07, 20) * 0.5 : 0));   /* the hit mark's tick, and the last hit's two notes: client/src/HudHit.cs */
        _w["snap"] = Make(0.09, (t, i) => N() * Ex(t, 80) * 0.9 + Sin(2300, t) * Ex(t, 110) * 0.3); _w["dry"] = Make(0.06, (t, i) => N() * Ex(t, 220) * 0.6 + Sin(3100, t) * Ex(t, 160) * 0.3);
        _w["ping"] = Make(0.4, (t, i) => N() * Ex(t, 130) * 0.6 + Sin(1650, t) * Ex(t, 16) * 0.22 + Sin(2490, t) * Ex(t, 22) * 0.14); _w["thud"] = Make(0.2, (t, i) => g3(N()) * Ex(t, 30) * 3);
        _w["discover"] = Make(1.4, (t, i) => (Sin(784, t) * 0.6 + Sin(1568, t) * 0.12) * Ex(t, 3.2) * Math.Min(1, t * 200) * 0.22 + (t < 0.16 ? 0 : (Sin(1175, t) * 0.6 + Sin(2350, t) * 0.1) * Ex(t - 0.16, 2.6) * Math.Min(1, (t - 0.16) * 200) * 0.2));   /* a soft rising fifth: something new on the chart */
        double Clk(double t, double t0, double k, double hz) => t < t0 ? 0 : N() * Ex(t - t0, k) * 0.5 + Sin(hz, t) * Ex(t - t0, k * 0.7) * 0.3; _w["reload"] = Make(2.4, (t, i) => Clk(t, 0.2, 140, 1900) + Clk(t, 0.55, 60, 420) + Clk(t, 1.55, 90, 700) + Clk(t, 1.62, 160, 2100) + Clk(t, 2.1, 70, 900) + Clk(t, 2.2, 120, 1500)); var su = Low(1800); _w["suit"] = Make(0.9, (t, i) => su(N()) * Ex(t, 4) * 0.6 + (t > 0.5 ? Sin(140, t) * Ex(t - 0.5, 25) * 0.5 : 0)); var ex = Low(3500); _w["spray"] = Make(0.9, (t, i) => ex(N()) * 0.5 * Math.Min(1, (0.9 - t) * 6)); _w["repair"] = Make(0.6, (t, i) => (Math.Sin(t * 60) > 0 ? N() * 0.2 : 0) + Sin(300 + t * 500, t) * 0.12);
        MakeCity(); MakeMachines(); MakeArms(); MakeAbyss(); MakeFall();
        foreach (var (n, e) in SoundBank.All) { var f = e.Files.Select(x => SoundBank.Load(x, e.Loop)).ToArray(); if (f.All(x => x != null)) _files[n] = f!; else GD.Print($"sound {n}: no file, synthesised"); }
        foreach (var n in new[] { "hum", "vent", "engine", "wind", "hiss", "fire", "warp", "station", "drill", "torch", "alarm", "jet", "breath", "static", "murmur", "crowd", "rover_motor", "rover_roll", "city", "street", "transit", "abyss" }) { if (!_files.ContainsKey(n) && !_w.ContainsKey(n)) continue; var p = new AudioStreamPlayer { Stream = _files.TryGetValue(n, out var fs) ? fs[0] : _w[n], VolumeDb = -80, Bus = n is "breath" or "static" or "murmur" ? "Master" : "World" }; AddChild(p); _loops[n] = p; p.Play(); } for (int i = 0; i < 28; i++) { var p = new AudioStreamPlayer(); AddChild(p); _pool.Add(p); }
        int g = AudioServer.BusCount; AudioServer.AddBus(); AudioServer.SetBusName(g, "Guns"); AudioServer.SetBusSend(g, "World"); AudioServer.AddBusEffect(g, _verb); AudioServer.AddBusEffect(g, new AudioEffectLimiter { CeilingDb = -0.5f, ThresholdDb = -4 });
        int s = AudioServer.BusCount; AudioServer.AddBus(); AudioServer.SetBusName(s, "Suit"); AudioServer.AddBusEffect(s, new AudioEffectLowPassFilter { CutoffHz = 1400 });   // what comes through the hands and the suit, air or not
        int b = AudioServer.BusCount; AudioServer.AddBus(); AudioServer.SetBusName(b, "Behind"); AudioServer.SetBusSend(b, "World"); AudioServer.AddBusEffect(b, new AudioEffectLowPassFilter { CutoffHz = 520, Resonance = 0.5f });   // through a shut door or a bulkhead: only the low part arrives
        Guns(); Aboard = new(this);
    }
    readonly Dictionary<string, float> _lin = new();
    /// <summary>Sets a looping sound's volume and pitch, eased in decibels from what it was. With fade (seconds) it is eased instead in plain loudness, at a steady pace, so a sound going away is heard dying over that time rather than cut short in a tenth of a second (going aboard or ashore).</summary>
    public void Loop(string n, float v, float pitch = 1, float fade = 0) { if (!_loops.TryGetValue(n, out var p)) return; if (_files.ContainsKey(n)) v *= SoundBank.All[n].Vol; p.PitchScale = pitch; if (fade > 0) { float l = Mathf.MoveToward(_lin.GetValueOrDefault(n, Mathf.DbToLinear(p.VolumeDb)), v, (float)GetProcessDeltaTime() / fade * Mathf.Max(Mathf.Max(v, _lin.GetValueOrDefault(n)), 0.02f)); _lin[n] = l; p.VolumeDb = l <= 0.001f ? -80 : Mathf.LinearToDb(l); return; } _lin.Remove(n); float db = v <= 0.001f ? -80 : Mathf.LinearToDb(v); p.VolumeDb = Mathf.Lerp(p.VolumeDb, db, 0.15f); }
    /// <summary>The stream for a sound with its volume and pitch: a recorded take at random when there are files, else the synthesised one.</summary>
    AudioStream? Pick(string n, ref float v, ref float pitch)
    {
        if (_files.TryGetValue(n, out var f)) { var e = SoundBank.All[n]; v *= e.Vol; pitch *= e.Lo + (float)_r.NextDouble() * (e.Hi - e.Lo); return f[_r.Next(f.Length)]; }
        pitch *= (float)(0.96 + _r.NextDouble() * 0.08); return _w.TryGetValue(n, out var s) ? s : SoundBank.All.TryGetValue(n, out var e2) && e2.Synth != null && _w.TryGetValue(e2.Synth, out var s2) ? s2 : null;
    }
    public void Play(string n, float v = 1, float pitch = 1, bool ui = false, string? bus = null) { if (Pick(n, ref v, ref pitch) is not { } s) return; var p = _pool[_next++ % _pool.Count]; p.StreamPaused = false; p.Stream = s; p.Bus = bus ?? (ui ? "Master" : "World"); p.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.001f, v)); p.PitchScale = pitch; p.Play(); }
    /// <summary>Stops every sound of the world where it is, and lets it go on later.</summary>
    public void Hold(bool on) { _held = on; foreach (var p in _loops.Values) p.StreamPaused = on; foreach (var p in _pool) if (p.Bus != "Master" || !on) p.StreamPaused = on; foreach (var p in _3d) if (IsInstanceValid(p)) p.StreamPaused = on; }

    // ---------------------------------------------------------------- sounds at a place
    AudioStreamPlayer3D Player3D(Node3D where, Vector3 pos, AudioStream s, string bus, float unit = 3, float max = 45)
    {   // a ship is twenty metres long: full volume within three metres, about a third at ten; no Godot air filter, the buses do that from what the sim knows. Something big and far off (a lander overhead) is given a larger unit and reach
        var p = new AudioStreamPlayer3D { Stream = s, Position = pos, Bus = bus, UnitSize = unit, MaxDistance = max, AttenuationFilterCutoffHz = 20500, DopplerTracking = AudioStreamPlayer3D.DopplerTrackingEnum.Disabled, PanningStrength = 0.8f };
        where.AddChild(p); _3d.Add(p); p.TreeExiting += () => _3d.Remove(p); return p;
    }
    /// <summary>A sound once, at a place in a ship or station (its local coordinates). Behind = heard through a shut door or the frame.</summary>
    public void At(Node3D where, Vector3 pos, string n, float v = 1, float pitch = 1, bool behind = false)
    {
        if (v < 0.005f || !IsInstanceValid(where) || Pick(n, ref v, ref pitch) is not { } s) return; var p = Player3D(where, pos, s, behind ? "Behind" : "World"); p.VolumeDb = Mathf.LinearToDb(v); p.PitchScale = pitch; p.Finished += p.QueueFree; p.Play();
    }
    /// <summary>A loop that runs at one place: two players, one heard straight through the air and one heard muffled, so a door shutting fades one into the other.</summary>
    public sealed class Spot
    {
        readonly AudioStreamPlayer3D _clear, _muffled; float _c, _m; public float Run; /* how far the machine is spun up, 0..1 */ public readonly string Name;
        internal Spot(Sfx x, Node3D where, Vector3 pos, string n, float unit = 3, float max = 45) { Name = n; float v = 1, pt = 1; var s = x.Pick(n, ref v, ref pt)!; Base = x._files.ContainsKey(n) ? SoundBank.All[n].Vol : 1; _clear = x.Player3D(where, pos, s, "World", unit, max); _muffled = x.Player3D(where, pos, s, "Behind", unit, max); float at = (float)(x._r.NextDouble() * s.GetLength()); foreach (var p in new[] { _clear, _muffled }) { p.VolumeDb = -80; p.Play(at); p.StreamPaused = x._held; } }   // both from the same moment, or the two would comb
        readonly float Base; public float Level;
        /// <summary>Volume straight through the air and through walls; eases there over a few frames.</summary>
        public void Set(float clear, float muffled, float pitch, float dt) { float k = 1 - Mathf.Exp(-dt * 6); _c = Mathf.Lerp(_c, clear * Base, k); _m = Mathf.Lerp(_m, muffled * Base, k); _clear.VolumeDb = _c < 0.002f ? -80 : Mathf.LinearToDb(_c); _muffled.VolumeDb = _m < 0.002f ? -80 : Mathf.LinearToDb(_m); _clear.PitchScale = _muffled.PitchScale = Mathf.Max(0.05f, pitch); }
        public bool Alive => IsInstanceValid(_clear) && IsInstanceValid(_muffled);
        public void Free() { if (IsInstanceValid(_clear)) _clear.QueueFree(); if (IsInstanceValid(_muffled)) _muffled.QueueFree(); }
    }
    public Spot Place(Node3D where, Vector3 pos, string n, float unit = 3, float max = 45) => new(this, where, pos, n, unit, max);
    public bool Has(string n) => _files.ContainsKey(n) || _w.ContainsKey(n);

    // ---------------------------------------------------------------- footsteps
    float _stride; bool _foot;
    /// <summary>Boots on the deck, one step every stride. In vacuum they still come up through the suit.</summary>
    public void Steps(Player p, float dt, bool vacuum)
    {
        float sp = (float)(p.Vel - p.Up * p.Vel.Dot(p.Up)).Length; if (!p.Walking || p.Grounded <= 0 || p.Seated || p.Dead || sp < 0.4f) { _stride = Mathf.Min(_stride, 0.55f); return; }
        _stride += sp * dt; float len = p.Crouched ? 0.5f : sp > 3 ? 0.95f : 0.72f; if (_stride < len) return; _stride -= len; _foot = !_foot;
        float v = Mathf.Clamp(0.45f + sp * 0.18f, 0.4f, 1.1f) * (p.Crouched ? 0.5f : 1) * (p.SuitOn ? 1.2f : 1); Play("step", vacuum ? v * 0.8f : v, (_foot ? 1 : 0.94f) * (p.SuitOn ? 0.9f : 1), bus: vacuum ? "Suit" : "World");
    }

    // ---------------------------------------------------------------- guns
    // A shot is layers, as in recorded gun sounds: the crack at the front, the body, a low punch, and the mechanism. Each has three takes so no two shots are the same.
    // The tail is not baked in: the Guns bus has a reverb set from the room the listener is in, so a cabin rings short and bright, a station hall rolls on, and vacuum has none.
    readonly AudioEffectReverb _verb = new() { RoomSize = 0.3f, Damping = 0.3f, Wet = 0.3f, Dry = 1, Spread = 0.8f, Hipass = 0.15f, PredelayMsec = 10, PredelayFeedback = 0.2f };
    /// <summary>The same room on everything else heard through the air: lighter than on the guns, which also pass through it, so a door or a dropped can sounds like the room it is in.</summary>
    readonly AudioEffectReverb _room = new() { RoomSize = 0.3f, Damping = 0.4f, Wet = 0.08f, Dry = 1, Spread = 0.7f, Hipass = 0.2f, PredelayMsec = 8, PredelayFeedback = 0.15f };
    const int HR = 44100;
    void Guns()
    {
        double Clk(double t, double t0, double k, double hz, double a = 1) { if (t < t0) return 0; double u = t - t0; return a * (N() * Ex(u, k * 1.7) * 0.55 + Sin(hz, u) * Ex(u, k) * 0.4 + Sin(hz * 1.47, u) * Ex(u, k * 1.25) * 0.25 + Sin(hz * 2.31, u) * Ex(u, k * 1.6) * 0.12); }
        for (int v = 0; v < 3; v++)
        {
            double f0 = 1 + (v - 1) * 0.05; var h1 = Low(5200 * f0, HR); var h2 = Low(1100 * f0, HR); var h3 = Low(380, HR); var r1 = Low(700, HR);
            var hc = Low(5200 * f0, HR); _w["gun_crack" + v] = Make(0.16, (t, i) => { double x = N(); return (i < 3 ? (i % 2 == 0 ? 0.95 : -0.7) : 0) + (x - hc(x)) * Ex(t, 150) * 0.8 + N() * Ex(t, 420) * 0.5; }, false, HR);
            var b1 = Low(2400 * f0, HR); var b2 = Low(2400 * f0, HR); var b3 = Low(260, HR); var b4 = Low(330, HR); _w["gun_body" + v] = Make(0.7, (t, i) => { double x = N(), y = b2(b1(x)); return (y - b3(y)) * Ex(t, 20) * 2.4 + b4(h3(N())) * Ex(t, 7) * 4.2 * Math.Min(1, t * 900); }, false, HR);   // two poles each way: the body is the middle, not hiss
            double ph = 0; _w["gun_punch" + v] = Make(0.45, (t, i) => { ph += 2 * Math.PI * (44 * f0 + 85 * Ex(t, 32)) / HR; return Math.Tanh(1.9 * Math.Sin(ph)) * Ex(t, 9) * 0.85 * Math.Min(1, t * 2000); }, false, HR);
            double j = v * 0.004; _w["gun_mech" + v] = Make(0.14, (t, i) => Clk(t, 0, 520, 3300 * f0, 0.45) + Clk(t, 0.015 + j, 190, 1850 * f0) + Clk(t, 0.052 + j, 150, 1280 * f0, 0.85), false, HR);
            var r2 = Low(650, HR); var r3 = Low(500, HR); var r4 = Low(500, HR); _w["gun_far" + v] = Make(1.2, (t, i) => r2(r1(N())) * Ex(t, 5.5) * 3.4 * Math.Min(1, t * 300) + Sin(52, t) * Ex(t, 6) * 0.35 + (t > 0.13 + v * 0.02 ? r4(r3(N())) * Ex(t - 0.13 - v * 0.02, 9) * 1.8 : 0), false, HR);   // far off only the low part arrives, and its echo a little after
            var c1 = Low(2600, HR); _w["tink" + v] = Make(0.35, (t, i) => Clk(t, 0, 60, 4200 * f0, 0.5) + Clk(t, 0.07 + j * 4, 90, 3900 * f0, 0.3) + Clk(t, 0.12 + j * 6, 130, 4100 * f0, 0.15), false, HR);
        }
        var m1 = Low(900, HR); _w["magout"] = Make(0.35, (t, i) => Clk(t, 0, 380, 2100, 0.6) + m1(N()) * (t > 0.03 && t < 0.2 ? 0.25 * Math.Sin((t - 0.03) / 0.17 * Math.PI) : 0), false, HR);
        _w["magdrop"] = Make(0.5, (t, i) => Clk(t, 0, 70, 760, 0.9) + Clk(t, 0.09, 110, 1150, 0.5) + Clk(t, 0.16, 150, 900, 0.25), false, HR);
        var m2 = Low(1600, HR); _w["magin"] = Make(0.3, (t, i) => m2(N()) * (t < 0.08 ? 0.35 * t / 0.08 : 0) + Clk(t, 0.08, 260, 1500, 1.1) + Clk(t, 0.095, 300, 2600, 0.5), false, HR);
        _w["slide"] = Make(0.35, (t, i) => Clk(t, 0, 160, 1150, 1.3) + Clk(t, 0.004, 240, 2450, 0.6) + Sin(180, t) * Ex(t, 30) * 0.3, false, HR);
    }
    /// <summary>For listening outside the game: writes the gun sounds as WAV files.</summary>
    public void Dump(string dir) { foreach (var (n, w) in _w) if (n.StartsWith("gun_") || n.StartsWith("tink") || n.StartsWith("mag") || n is "slide" or "snap" or "ping" or "thud" or "dry" or "fall") w.SaveToWav($"{dir}/{n}.wav"); }
    /// <summary>Sets the reverb to the room the listener is in: its volume in cubic metres and how much air is in it.</summary>
    public void Room(float volume, float air)
    {
        float size = Mathf.Clamp(Mathf.Log(Mathf.Max(volume, 4)) / Mathf.Log(10) / 3.7f, 0.12f, 0.95f), a = Mathf.Clamp(air * 1.4f, 0, 1); float k = 0.08f;
        _verb.RoomSize = Mathf.Lerp(_verb.RoomSize, size, k); _verb.Wet = Mathf.Lerp(_verb.Wet, a * (0.22f + 0.34f * size), k); _verb.Damping = Mathf.Lerp(_verb.Damping, 0.18f + 0.3f * size, k); _verb.PredelayMsec = Mathf.Lerp(_verb.PredelayMsec, Mathf.Clamp(Mathf.Pow(Mathf.Max(volume, 4), 1 / 3f) * 2.6f, 4, 60), k); _verb.PredelayFeedback = Mathf.Lerp(_verb.PredelayFeedback, size < 0.4f ? 0.32f : 0.12f, k);
        _room.RoomSize = _verb.RoomSize; _room.Damping = Mathf.Min(0.9f, _verb.Damping + 0.15f); _room.Wet = _verb.Wet * 0.4f; _room.PredelayMsec = _verb.PredelayMsec; _room.PredelayFeedback = _verb.PredelayFeedback * 0.6f;
    }
    /// <summary>A shot: one's own, or somebody's at a distance. In vacuum one's own still comes through the hands and the suit.</summary>
    public void Gun(bool own, float dist, bool vacuum)
    {
        int v = _r.Next(3); float P() => (float)(0.97 + _r.NextDouble() * 0.06);
        if (own)
        {
            if (_files.ContainsKey("pistol")) { Play("pistol", 1, 1, bus: "Guns"); Play("gun_punch" + _r.Next(3), 0.55f, P(), bus: "Guns"); }   /* the recording, with the thump through the hands under it */
            else { Play("gun_crack" + v, 0.85f, P(), bus: "Guns"); Play("gun_body" + _r.Next(3), 1, P(), bus: "Guns"); Play("gun_punch" + _r.Next(3), 1, P(), bus: "Guns"); } Play("gun_mech" + _r.Next(3), 0.5f, P(), bus: "Guns");
            if (vacuum) { Play("gun_punch" + v, 0.9f, P(), bus: "Suit"); Play("gun_mech" + v, 0.7f, P(), bus: "Suit"); Play("gun_body" + v, 0.35f, 0.8f, bus: "Suit"); }
            return;
        }
        float near = 1 / (1 + dist * 0.12f), far = Mathf.Clamp((dist - 6) / 30, 0, 1);
        float fv = Mathf.Clamp(0.9f / (1 + dist * 0.025f), 0.02f, 0.9f) * (0.3f + 0.7f * far);
        if (_files.ContainsKey("pistol")) { Play("pistol", 0.95f * near * (1 - far * 0.8f), 1, bus: "Guns"); Play("gun_punch" + v, 0.35f * near, P(), bus: "Guns"); Play("pistol_far", fv, 1, bus: "Guns"); return; }
        Play("gun_crack" + v, 0.7f * near * (1 - far), P(), bus: "Guns"); Play("gun_body" + v, 1.1f * near * (1 - far * 0.7f), P(), bus: "Guns"); Play("gun_punch" + v, 0.6f * near, P(), bus: "Guns"); Play("gun_far" + v, fv, P(), bus: "Guns");
    }
    public void Quiet() { foreach (var n in _loops.Keys) Loop(n, 0); Aboard.Quiet(); }
    /// <summary>The ship around the player: its machines, doors and breakers, each at its place.</summary>
    public ShipSound Aboard = null!;
    /// <summary>Sound needs air. In vacuum only what comes through the suit is left.</summary>
    public void Air(float p) => _lp.CutoffHz = Mathf.Lerp(_lp.CutoffHz, Mathf.Lerp(260, 20000, Mathf.Clamp(p * 1.6f, 0, 1)), 0.1f);
}
