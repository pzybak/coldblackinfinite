namespace ColdBlack.Sim;

/// <summary>Ships that jump together: the leader's jump course is everybody's, planned for the worst of them; each drive charges, and when all are charged and clear of the wells a short countdown runs and they jump at once and come out in formation.</summary>
public class Convoy
{
    public string Id = "";
    /// <summary>The leader: the player whose ship leads.</summary>
    public string Lead = "";
    /// <summary>The ships, the leader's first; each one's place in the list is her place in the formation.</summary>
    public List<string> Ships = new();
    /// <summary>Players asked to bring their ship.</summary>
    public List<string> Asked = new();
    /// <summary>Seconds left of the countdown to the jump, or -1.</summary>
    public double Count = -1;
    /// <summary>What the convoy is holding for, as last said on the radio.</summary>
    public string Held = "";
}

public partial class Ship
{
    /// <summary>The ship the follow autopilot (mode 6) keeps station on: the convoy's leader, or a syndicate mate's ship.</summary>
    public string Follow = "";
}

public partial class World
{
    public List<Convoy> Convoys = new();
    public const int ConvoyMost = 8;
    /// <summary>The countdown once every drive is charged, seconds; how far apart ships come out of a jump together, metres; and how far from the leader a member may be and still jump with the convoy, metres.</summary>
    public const double Countdown = 5, Spacing = 600, ConvoyRange = 5e9;

    public Convoy? ConvoyOf(Ship s) { foreach (var c in Convoys) if (c.Ships.Contains(s.Id)) return c; return null; }
    bool SameConvoy(Player a, Player b) => Mine(a) is { } x && Mine(b) is { } y && ConvoyOf(x) is { } c && c == ConvoyOf(y);
    /// <summary>The ship leading a convoy, or null.</summary>
    public Ship? LeadOf(Convoy c) => c.Ships.Count == 0 ? null : Ship_(c.Ships[0]);
    /// <summary>Her place in her convoy's formation: 0 leads.</summary>
    public int SlotOf(Ship s) => ConvoyOf(s)?.Ships.IndexOf(s.Id) ?? 1;

    /// <summary>The convoy's course for one of its ships: the leader's destination, planned for the convoy's worst: the shortest reach, and the fuel stops for the tank that goes least far on the least fuel. The legs' fuel is hers.</summary>
    public List<JumpDrive.Leg>? ConvoyRoute(Convoy c, Ship s)
    {
        var lead = LeadOf(c); if (lead == null || lead.JumpDest == "") return null; var a = Stars.Get(s.SysId); var b = Stars.Get(NextStop(lead)); if (a == null || b == null) return null; if (a.Id == b.Id) return new(); if (a.To(b) > RoutePlan.SimMost) return null;   /* the leader's next waypoint: a long course is flown a stretch at a time */
        double reach = double.MaxValue, tank = double.MaxValue, start = double.MaxValue;
        foreach (var id in c.Ships)
        {
            if (Ship_(id) is not { Destroyed: false } x) continue; double m = JumpDrive.Mass(x); reach = Math.Min(reach, Math.Floor(JumpDrive.Range(m, x.Drive) * 100) / 100);
            double per = JumpDrive.Fuel(m + Math.Max(0, x.FuelMax - x.Fuel) * JumpDrive.FuelTonnes, 1) * x.JumpBurn; tank = Math.Min(tank, x.FuelMax / per); start = Math.Min(start, Math.Floor(x.Fuel / JumpDrive.FuelStep) * JumpDrive.FuelStep / per);
        }
        tank = Math.Floor(tank * 100) / 100; start = Math.Floor(start * 10) / 10;   /* in light years of the worst ship; rounded, so the plan stays the same while the numbers barely move */
        var path = Stars.Path(a, b, reach, lead.JumpFewest, tank, start, 1); if (path == null) return null; var legs = new List<JumpDrive.Leg>(); double f = start, mass = JumpDrive.Mass(s);
        for (int i = 1; i < path.Length; i++)
        {
            double ly = path[i - 1].To(path[i]); bool fill = false;
            if (Stars.Fuelled(path[i - 1])) { double need = 0; for (int k = i; k < path.Length; k++) { need += path[k - 1].To(path[k]); if (Stars.Fuelled(path[k])) break; } if (f < need - 1e-9) { fill = true; f = tank; } }
            f -= ly; legs.Add(new(path[i - 1], path[i], ly, JumpDrive.Fuel(mass, ly) * s.JumpBurn, fill));
        }
        return legs;
    }

    void ConvoyCmd(Player p, CSyn c)
    {
        var s = Mine(p); var cv = s == null ? null : ConvoyOf(s);
        switch (c.What)
        {
            case "convoy":
                {
                    if (s == null || cv != null) { if (cv != null) Tell(p, "Your ship is in a convoy already"); return; } int n = 1; while (Convoys.Any(x => x.Id == "c" + n)) n++;
                    Convoys.Add(new() { Id = "c" + n, Lead = p.Id, Ships = { s.Id } }); Tell(p, $"Convoy formed. {s.Name} leads: her jump course is the convoy's"); break;
                }
            case "cinvite":
                {
                    if (cv == null || cv.Lead != p.Id || Who(c.Id) is not { } q || q == p) return; if (Mine(q) == null) { Tell(p, $"{q.Name} has no ship"); return; }   /* any player: a convoy needs no syndicate, and ships of different syndicates or none jump together */
                    if (Mine(q) is { } qs && ConvoyOf(qs) != null) { Tell(p, $"{q.Name}'s ship is in a convoy already"); return; } if (cv.Asked.Contains(q.Id)) return; if (cv.Asked.Count >= 16) cv.Asked.RemoveAt(0); cv.Asked.Add(q.Id);
                    Tell(q, $"{p.Name} asks you to bring your ship into their convoy"); Tell(p, $"{q.Name} is asked to join the convoy"); break;
                }
            case "cjoin":
                {
                    var j = Convoys.FirstOrDefault(x => x.Id == c.Id); if (j == null || !j.Asked.Contains(p.Id) || s == null || cv != null) return; if (j.Ships.Count >= ConvoyMost) { Tell(p, "The convoy is full"); return; }
                    foreach (var x in Convoys) x.Asked.Remove(p.Id); j.Ships.Add(s.Id); s.Follow = j.Ships[0]; ConvoyRadio(j, $"{p.Name}'s {s.Name} joined the convoy, number {j.Ships.Count} in the formation"); break;
                }
            case "cdecline": Convoys.FirstOrDefault(x => x.Id == c.Id)?.Asked.Remove(p.Id); break;
            case "cdrop":
                {
                    if (cv == null || cv.Lead != p.Id) return; var o = Ship_(c.Id) ?? (Who(c.Id) is { } q ? Mine(q) : null); if (o == null || o == s || !cv.Ships.Contains(o.Id)) return;
                    ConvoyRadio(cv, $"The leader dropped {o.Name} from the convoy"); Drop(cv, o); break;
                }
            case "cleave": if (cv != null && s != null) { ConvoyRadio(cv, $"{s.Name} left the convoy"); Drop(cv, s); } break;
        }
    }
    /// <summary>Takes a ship out of a convoy: her course is her own again. If she led, the next ship leads; the last one out ends it.</summary>
    void Drop(Convoy cv, Ship s)
    {
        cv.Ships.Remove(s.Id); cv.Count = -1; cv.Held = ""; if (s.Jumping == 1) { s.Jumping = 0; s.JumpT = 0; } if (s.Autopilot == 6) SetAutopilot(s, 0); s.Follow = "";
        if (cv.Ships.Count == 0) { Convoys.Remove(cv); return; } if (cv.Ships.Count == 1 && Ship_(cv.Ships[0]) is { } last) { last.Follow = ""; if (last.Autopilot == 6) SetAutopilot(last, 0); }
        if (LeadOf(cv) is { } l && l.Owner != cv.Lead) { cv.Lead = l.Owner; l.Follow = ""; foreach (var id in cv.Ships.Skip(1)) if (Ship_(id) is { } x) x.Follow = l.Id; ConvoyRadio(cv, $"{l.Name} leads the convoy now"); }
    }
    /// <summary>A line on the convoy's radio: said in every ship of it.</summary>
    void ConvoyRadio(Convoy cv, string t) { foreach (var id in cv.Ships) if (Ship_(id) is { } x) Say(x, "Convoy: " + t); }
    string Flown(Ship s) => Who(s.Owner)?.Name is { } n ? $"{n}'s {s.Name}" : s.Name;

    /// <summary>Once a tick on the server: each convoy's course follows its leader's, and when every drive is charged, in the same system, within range of the leader and bound for the same star, the countdown runs and they jump together. Anything else holds the convoy, said once on the radio.</summary>
    void ConvoyStep()
    {
        if (Mirror) return;
        foreach (var cv in Convoys.ToList())
        {
            foreach (var id in cv.Ships.ToList()) if (Ship_(id) is not { Destroyed: false } x || Who(x.Owner) == null) { cv.Ships.Remove(id); if (Ship_(id) is { } gone) gone.Follow = ""; }
            if (cv.Ships.Count == 0) { Convoys.Remove(cv); continue; } if (cv.Ships.Count == 1) { cv.Count = -1; Ship_(cv.Ships[0])!.Follow = ""; continue; }   /* a leader waiting for the others flies alone */
            var lead = LeadOf(cv)!; if (lead.Owner != cv.Lead) cv.Lead = lead.Owner; var ships = cv.Ships.Select(id => Ship_(id)!).ToList();
            foreach (var x in ships.Skip(1)) { x.SetJump(lead.JumpDest); x.JumpFewest = lead.JumpFewest; x.Follow = lead.Id; }
            if (ships.Any(x => x.Jumping == 2) || !ships.Any(x => x.Jumping == 1)) { cv.Count = -1; if (!ships.Any(x => x.Jumping == 1)) cv.Held = ""; continue; }
            string hold = ""; bool ready = true; string? hop = null;
            foreach (var x in ships)
            {
                Enter(x.SysId); var legs = RouteOf(x); var to = legs is { Count: > 0 } ? legs[0].To.Id : "";
                if (x.SysId != lead.SysId) { hold = $"{Flown(x)} is in another system"; ready = false; break; }
                if ((x.Pos - lead.Pos).Length > ConvoyRange) { hold = $"{Flown(x)} is out of range, {(x.Pos - lead.Pos).Length / 1e9:0.0} million km from the leader"; ready = false; break; }
                if (x.Jumping != 1) { hold = $"{Flown(x)}{(CantJump(x) is { } why ? ": " + why : " has not charged the drive")}"; ready = false; break; }
                if (hop != null && to != hop) { hold = $"{Flown(x)} is bound for another star"; ready = false; break; } hop ??= to; if (x.JumpT < JumpDrive.Charge) ready = false;
            }
            if (hold != "") { if (hold != cv.Held) { ConvoyRadio(cv, $"holding. {hold}"); cv.Held = hold; } cv.Count = -1; continue; }
            if (!ready) { if (cv.Count >= 0) ConvoyRadio(cv, "countdown stopped"); cv.Count = -1; continue; }
            if (cv.Count < 0) { cv.Count = Countdown; cv.Held = ""; ConvoyRadio(cv, $"all drives charged. Jumping together in {Countdown:0}"); continue; }
            cv.Count -= Dt; if (cv.Count > 0) continue; cv.Count = -1;
            var first = ships.Select(x => RouteOf(x)![0]).ToList();   /* every leg worked out before anybody goes: the course is planned on all of them as they are now */
            for (int k = 0; k < ships.Count; k++) { Enter(ships[k].SysId); Leap(ships[k], k, first[k]); }
        }
    }
    /// <summary>Where a ship comes out of a jump in formation: abreast of the leader on alternate sides, a little above and behind, <see cref="Spacing"/> apart.</summary>
    static D3 Formation(int slot, D3 side, D3 up, D3 back) { if (slot <= 0) return D3.Zero; int r = (slot + 1) / 2; return side * ((slot % 2 == 1 ? 1 : -1) * r * Spacing) + up * (r * Spacing * 0.25) + back * (r * Spacing * 0.5); }
}
