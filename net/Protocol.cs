using ColdBlack.Sim; using ColdBlack.Sim.Computer;
namespace ColdBlack.Net;

public static class Protocol
{
    /// <summary>Raised whenever anything that is sent changes shape, including the simulation's classes. Both sides must have the same.</summary>
    public const int Version = 31; public const int Port = 27415; public const string Tag = "coldblackinfinite";
    /// <summary>Ticks between positions and between checks for changes. Ticks are 60 a second.</summary>
    public const int PoseEvery = 3, StateEvery = 6, SlowEvery = 60;
    public const int MaxFromClient = 200 * 1024, MaxFromServer = 32 << 20, Datagram = 960;
}
/// <summary>First byte of every message.</summary>
public enum Msg : byte { Hello = 1, Answer, Auth, Welcome, Refused, Input, Command, Pose, People, Ships, State, Ready, Event, Kick, Ping }

/// <summary>One end of a connection, whatever carries it.</summary>
public interface IWire { void Send(byte[] data, bool reliable); void Close(string why); string Address { get; } int Ping { get; } }

/// <summary>How somebody stands or floats: all that their own movement depends on.</summary>
public struct Stance
{
    public string Frame; public D3 Pos, Vel, Up; public Quat Rot; public double Pitch, Look, Stamina, Blackout, Swept; public int Grounded, Flags;
    const int W = 1, C = 2, S = 4, A = 8, U = 16, B = 32, D = 64, T = 128, L = 256, O = 512;
    public static Stance Of(Player p) => new() { Frame = p.Frame, Pos = p.Pos, Vel = p.Vel, Up = p.Up, Rot = p.Rot, Pitch = p.Pitch, Look = p.Look, Stamina = p.Stamina, Blackout = p.Blackout, Swept = p.Swept, Grounded = p.Grounded, Flags = FlagsOf(p) };
    public static int FlagsOf(Player p) => (p.Walking ? W : 0) | (p.Crouched ? C : 0) | (p.Seated ? S : 0) | (p.Asleep ? A : 0) | (p.SuitOn ? U : 0) | (p.Boots ? B : 0) | (p.Dead ? D : 0) | (p.AtTerminal ? T : 0) | (p.Lamp ? L : 0) | (p.AtSensors ? O : 0);
    public static void SetFlags(Player p, int f) { p.Walking = (f & W) != 0; p.Crouched = (f & C) != 0; p.Seated = (f & S) != 0; p.Asleep = (f & A) != 0; p.SuitOn = (f & U) != 0; p.Boots = (f & B) != 0; p.Dead = (f & D) != 0; p.AtTerminal = (f & T) != 0; p.Lamp = (f & L) != 0; p.AtSensors = (f & O) != 0; }
    public readonly void To(Player p) { p.Frame = Frame; p.Pos = Pos; p.Vel = Vel; p.Up = Up; p.Rot = Rot; p.Pitch = Pitch; p.Look = Look; p.Stamina = Stamina; p.Blackout = Blackout; p.Swept = Swept; p.Grounded = Grounded; SetFlags(p, Flags); }
    public readonly void Write(Writer w) { w.Str(Frame); w.D3(Pos); w.D3(Vel); w.D3(Up); w.Quat(Rot); w.Double(Pitch); w.Double(Look); w.Double(Stamina); w.Float(Blackout); w.Double(Swept); w.UInt((ulong)Grounded); w.UInt((ulong)Flags); }
    public static Stance Read(ref Reader r) => new() { Frame = r.Text(), Pos = r.D3(), Vel = r.D3(), Up = r.D3(), Rot = r.Quat(), Pitch = r.Double(), Look = r.Double(), Stamina = r.Double(), Blackout = r.Float(), Swept = r.Double(), Grounded = (int)r.UInt(), Flags = (int)r.UInt() };
    /// <summary>Whether a prediction was as good as right.</summary>
    public readonly bool Near(in Stance o) => Frame == o.Frame && (Flags & ~L) == (o.Flags & ~L) && (Pos - o.Pos).LengthSq < 1e-4 && (Vel - o.Vel).LengthSq < 4e-3 && Up.Equals(o.Up) && Math.Abs(Pitch - o.Pitch) < 2e-3 && Math.Abs(Look - o.Look) < 2e-3 && Same(Rot, o.Rot);
    public static bool Same(Quat a, Quat b) => Math.Abs(a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W) > 0.999999;
}

/// <summary>A ship's motion, exactly: what its flight depends on. Positions are sent relative to the nearest place, so rounding on another machine, or a clock a moment off, does not matter.</summary>
public struct Motion
{
    public string Id, Site; public int Body; public D3 Rel, Vel, RefVel, AngVel, Strafe, Rates; public Quat Rot; public double Throttle, ScCharge, ScSpeed, DockT; public int Autopilot, Bits, Bay; public Sc Super; public DockState Dock; public string DockedAt;
    public static Motion Of(World w, Ship s)
    {
        var (site, body) = w.Anchor(s.Pos); var (p, v) = w.AnchorAt(site, body)!.Value;
        return new() { Id = s.Id, Site = site, Body = body, Rel = s.Pos - p, Vel = s.Vel - v, RefVel = s.RefVel - v, AngVel = s.AngVel, Strafe = s.Strafe, Rates = s.Rates, Rot = s.Rot, Throttle = s.Throttle, ScCharge = s.ScCharge, ScSpeed = s.ScSpeed, DockT = s.DockT, Autopilot = s.Autopilot, Bits = (s.Assist ? 1 : 0) | (s.CpuControl ? 2 : 0), Bay = s.Bay, Super = s.Super, Dock = s.Dock, DockedAt = s.DockedAt };
    }
    /// <summary>Only at the moment the world's clock shows the time it was taken.</summary>
    public readonly void To(World w, Ship s)
    {
        if (w.AnchorAt(Site, Body) is not { } a) return; s.Pos = a.pos + Rel; s.Vel = a.vel + Vel; s.RefVel = a.vel + RefVel; s.AngVel = AngVel; s.Strafe = Strafe; s.Rates = Rates; s.Rot = Rot; s.Throttle = Throttle; s.ScCharge = ScCharge; s.ScSpeed = ScSpeed; s.DockT = DockT; s.Autopilot = Autopilot; s.Assist = (Bits & 1) != 0; s.CpuControl = (Bits & 2) != 0; s.Bay = Bay; s.Super = Super; s.Dock = Dock; s.DockedAt = DockedAt; w.Moved(s); w.Reseat(s);
    }
    public readonly void Write(Writer w) { w.Str(Id); w.Str(Site); w.Int(Body); w.D3(Rel); w.D3(Vel); w.D3(RefVel); w.D3(AngVel); w.Small(Strafe); w.Small(Rates); w.Quat(Rot); w.Float(Throttle); w.Float(ScCharge); w.Double(ScSpeed); w.Double(DockT); w.Int(Autopilot); w.Byte((byte)Bits); w.Int(Bay); w.Byte((byte)Super); w.Byte((byte)Dock); w.Str(DockedAt); }
    public static Motion Read(ref Reader r) => new() { Id = r.Text(), Site = r.Text(), Body = (int)r.Int(), Rel = r.D3(), Vel = r.D3(), RefVel = r.D3(), AngVel = r.D3(), Strafe = r.Small(), Rates = r.Small(), Rot = r.Quat(), Throttle = r.Float(), ScCharge = r.Float(), ScSpeed = r.Double(), DockT = r.Double(), Autopilot = (int)r.Int(), Bits = r.Byte(), Bay = (int)r.Int(), Super = (Sc)r.Byte(), Dock = (DockState)r.Byte(), DockedAt = r.Text() };
    public readonly bool Near(in Motion o) => Site == o.Site && Body == o.Body && Dock == o.Dock && Super == o.Super && Autopilot == o.Autopilot && Bits == o.Bits && Bay == o.Bay && (Rel - o.Rel).Length < 0.02 + ScSpeed * 1e-4 && (Vel - o.Vel).LengthSq < 2e-3 && (AngVel - o.AngVel).LengthSq < 1e-5 && Stance.Same(Rot, o.Rot);
}
/// <summary>A ship somebody can only see: enough to draw it and to carry it on between messages.</summary>
public struct Sight
{
    public string Id, Site, DockedAt; public int Body, Bay; public D3 Rel, Vel, AngVel, Felt; public Quat Rot; public double DockT, ScSpeed; public Sc Super; public DockState Dock;
    public static void Write(Writer w, World W, Ship s)
    {
        w.Str(s.Id); w.Byte((byte)s.Dock); if (s.Dock != DockState.Free) { w.Str(s.DockedAt); w.Int(s.Bay); w.Float(s.DockT); if (s.Dock != DockState.Settling) return; }
        var (site, body) = W.Anchor(s.Pos); var (p, v) = W.AnchorAt(site, body)!.Value; w.Str(site); w.Int(body); if (site != "") w.Small(s.Pos - p); else w.D3(s.Pos - p); w.Small(s.Vel - v); w.Small(s.AngVel); w.Turn(s.Rot); w.Small(s.Felt); w.Byte((byte)s.Super); if (s.Super == Sc.On) w.Double(s.ScSpeed);
    }
    public static Sight Read(ref Reader r)
    {
        var s = new Sight { Id = r.Text(), Dock = (DockState)r.Byte(), DockedAt = "", Site = "", Rot = Quat.Identity }; if (s.Dock != DockState.Free) { s.DockedAt = r.Text(); s.Bay = (int)r.Int(); s.DockT = r.Float(); if (s.Dock != DockState.Settling) return s; }
        s.Site = r.Text(); s.Body = (int)r.Int(); s.Rel = s.Site != "" ? r.Small() : r.D3(); s.Vel = r.Small(); s.AngVel = r.Small(); s.Rot = r.Turn(); s.Felt = r.Small(); s.Super = (Sc)r.Byte(); if (s.Super == Sc.On) s.ScSpeed = r.Double(); return s;
    }
}
/// <summary>Somebody else, small enough to send a whole crowd: to 5 mm and a fraction of a degree.</summary>
public struct Figure
{
    public D3 Pos, Vel, Up; public Quat Rot; public double Pitch; public int Flags; const double Grain = 0.005;
    static void V(Writer w, D3 v, double g) { w.Int((long)Math.Round(v.X / g)); w.Int((long)Math.Round(v.Y / g)); w.Int((long)Math.Round(v.Z / g)); } static D3 V(ref Reader r, double g) => new(r.Int() * g, r.Int() * g, r.Int() * g);
    static int Axis(D3 u) { for (int i = 0; i < 3; i++) if (Math.Abs(u[i]) > 0.9) return i * 2 + (u[i] > 0 ? 0 : 1); return 0; }
    public static void Write(Writer w, Player q)
    {
        bool still = q.Vel.LengthSq < 1e-4; w.UInt((ulong)(Stance.FlagsOf(q) << 1 | (still ? 1 : 0))); V(w, q.Pos, Grain); if (!still) V(w, q.Vel, 0.02); w.Byte((byte)Axis(q.Up)); w.Turn(q.Rot); w.Short((int)(q.Pitch * 10000));
    }
    public static Figure Read(ref Reader r) { int f = (int)r.UInt(); var g = new Figure { Flags = f >> 1, Pos = V(ref r, Grain), Vel = (f & 1) != 0 ? D3.Zero : V(ref r, 0.02) }; int a = r.Byte() % 6; g.Up = D3.Zero.With(a / 2, a % 2 == 0 ? 1 : -1); g.Rot = r.Turn(); g.Pitch = r.Short() / 10000.0; return g; }
}
/// <summary>Everybody on the server, for the player list, and the syndicates they are in with their emblems.</summary>
public class Roster { public List<Seat> L = new(); public int Max; public string Server = ""; /* every syndicate with somebody online, with its emblem */ public List<SynCard> Syns = new(); public class Seat { public string Id = "", Name = ""; public bool Admin; public int Ping; public string Ship = ""; public bool Asleep; } }
/// <summary>What others can see of somebody near them, apart from where they are.</summary>
public class Looks { public string Id = ""; public Style Style = new(); public Drop? Load; public string Held = "", Hand = ""; public double Env; }
/// <summary>What everybody shares and that hardly ever changes.</summary>
public class Common { public Rules Rules = new(); public bool Permadeath, Debug; public HashSet<string> Charted = new(); public Dictionary<string, Discovery> Discovered = new(); public Dictionary<string, Sighting> Piracy = new(); public List<Bounty> Bounties = new(); public Dictionary<string, Spot> Spots = new(); public List<SiteDef> Roaming = new(); public Dictionary<string, int> Mined = new(); }

/// <summary>The commands a client may send besides its controls. Anything else is refused before it is read.</summary>
public static class Orders
{
    delegate Cmd Get(ref Reader r); static readonly (Type t, Action<Writer, Cmd> put, Get get)[] L = { E<CShip>(), E<CItem>(), E<CSlot>(), E<CTrade>(), E<CKey>(), E<CLeaveTerminal>(), E<CFlash>(), E<CDebug>(), E<CRespawn>(), E<CCheat>(), E<CCrew>(), E<CSay>(), E<CSyn>(), E<CSensor>(), E<CGun>(), E<CHail>(), E<CTell>(), E<CStyle>() };
    static (Type, Action<Writer, Cmd>, Get) E<T>() where T : Cmd => (typeof(T), (w, c) => Codec<T>.Write(w, (T)c), (ref Reader r) => Codec<T>.Read(ref r) ?? throw new BadMessage("empty command"));
    public static bool Write(Writer w, Cmd c) { int i = Array.FindIndex(L, x => x.t == c.GetType()); if (i < 0) return false; w.Byte((byte)i); L[i].put(w, c); return true; }
    public static Cmd Read(ref Reader r) { int i = r.Byte(); if (i >= L.Length) throw new BadMessage("unknown command"); var c = L[i].get(ref r); foreach (var p in c.GetType().GetProperties()) if (p.PropertyType == typeof(string) && p.GetValue(c) == null) throw new BadMessage("missing text"); else if (p.PropertyType == typeof(double) && p.GetValue(c) is double d && !double.IsFinite(d)) throw new BadMessage("bad number"); return c; }
    public static void Controls(Writer w, in MoveInput m) { w.Byte((byte)((m.Sprint ? 1 : 0) | (m.Crouch ? 2 : 0) | (m.Jump ? 4 : 0) | (m.Use ? 8 : 0) | (m.Alt ? 16 : 0) | (m.Fire ? 32 : 0))); w.Byte((byte)Math.Clamp(m.Pick, 0, 10)); foreach (var v in new[] { m.X, m.Y, m.Z, m.Roll }) w.Byte((byte)(sbyte)Math.Round(Math.Clamp(v, -1, 1) * 127)); w.Float(m.LookX); w.Float(m.LookY); }
    public static MoveInput Controls(ref Reader r) { int b = r.Byte(), pick = Math.Min((int)r.Byte(), 9); double A(ref Reader r) => Math.Max(-1, (sbyte)r.Byte() / 127.0); return new(A(ref r), A(ref r), A(ref r), A(ref r), Finite(r.Float()), Finite(r.Float()), (b & 1) != 0, (b & 2) != 0, (b & 4) != 0, (b & 8) != 0, (b & 16) != 0, (b & 32) != 0, pick); }
    static double Finite(double v) => double.IsFinite(v) ? v : 0;
    /// <summary>The controls as the server will read them back, so both sides compute with the same numbers.</summary>
    public static MoveInput Rounded(in MoveInput m) { var w = new Writer(); Controls(w, m); var r = new Reader(w.Span); return Controls(ref r); }
    public static void Stick(Writer w, CFly f) { w.Float(f.Throttle); w.Float(f.StrafeX); w.Float(f.StrafeY); w.Float(f.Pitch); w.Float(f.Yaw); w.Float(f.Roll); }
    public static CFly Stick(ref Reader r) => new(Finite(r.Float()), Finite(r.Float()), Finite(r.Float()), Finite(r.Float()), Finite(r.Float()), Finite(r.Float()));
    public static CFly Rounded(CFly f) { var w = new Writer(); Stick(w, f); var r = new Reader(w.Span); return Stick(ref r); }
}
