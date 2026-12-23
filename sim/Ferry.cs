namespace ColdBlack.Sim;

/// <summary>A ship being brought to her owner by a hired ferry pilot: where she was berthed, the station she is bound for and its system, what was paid (the fee and the fuel), the jumps planned and made, when it began and when she is reckoned to arrive.
/// Put in: something went wrong (she was badly hit, she was refused, she could not go on, or her owner called it off) and the pilot is taking her to the nearest station that will have her instead, then leaving her there.</summary>
public class Ferry
{
    public string From = "", To = "", Sys = "", At = ""; public int Fee, Fuel, Price, Jumps, Hops, Tries; public double Started, Eta, Told = -99;
    /// <summary>Whether she has left the bay she was sent for from: from then on calling it off refunds nothing.</summary>
    public bool Left, PutIn; public string Why = "";
}
/// <summary>What sending for a ship costs and takes: the ship, the station she is at and the one she would come to, the jumps and light years, the fuel the trip burns and its cost, the pilot's fee, the price in all, and the time reckoned, seconds.</summary>
public class SendQuote { public string Ship = "", From = "", To = ""; public int Jumps, Fuel, FuelCost, Fee, Price; public double Ly, Time; }

public partial class Ship
{
    /// <summary>The ferry bringing her to her owner, or null.</summary>
    public Ferry? Ferry;
}

/// <summary>"Send here": a ship of the player's berthed at another station flies herself to the station where they are, under a hired ferry pilot. She really flies it: up from storage, out of the bay, the jump autopilot through every star on the way
/// (filling her tanks where the course says to), and the docking autopilot into a bay here, so she arrives after the real travel time with the fuel burned. Her system runs while she flies, as if her pilot were a player.
/// Paid before she leaves: the fuel the trip burns (each jump's, and a little for flying in each system), at the price where she is, and the pilot's fee. The pilot puts that fuel in her tanks before she leaves, as far as it fits, and buys the rest at the stops her course makes, already paid for. Time stands still for her while her owner is away, as it does for everything of theirs. See docs/fleet.md.</summary>
public partial class World
{
    // ---- tuning (first guesses)
    /// <summary>The pilot's fee: so much for taking her, and so much for each jump.</summary>
    public const int FerryBase = 600, FerryJump = 300;
    /// <summary>Ferries one player may have under way at once: each keeps her system running.</summary>
    public const int FerriesEach = 2;
    /// <summary>The hull below which the pilot will not take her (%), and below which, hit on the way, he breaks off and puts in at the nearest station.</summary>
    public const double FerryFit = 50, FerryBail = 35;
    /// <summary>The time reckoned, s: up from the bay and out to the jump (or across the system), each jump, and in from the edge of the last system to a bay. Measured on the autopilots (tests "send here": 420 s across a system, 470 s with one jump).</summary>
    public const double FerryOut = 210, FerryLeg = 90, FerryIn = 240;
    /// <summary>Fuel reckoned for flying in each system on the way, beyond the jumps themselves.</summary>
    public const double FerryCruise = 2;
    /// <summary>The longest jump course a pilot takes, light years in a straight line.</summary>
    public const double FerryReach = 120;

    /// <summary>Why this player cannot send for this ship to where they are now, or null; with the quote when they can.</summary>
    public SendQuote? QuoteSend(Player p, Ship? s, out string why)
    {
        why = ""; var to = StationOf(p); string? no = null;
        if (to == null) no = "Ships are sent for from a station's berth desk"; else if (s == null || s.Owner != p.Id || s.Destroyed) no = "No such ship of yours";
        else if (s.Ferry != null) no = $"{s.Name} is already on her way to {NameOf(s.Ferry.To)}"; else if (s.Dock is not (DockState.Docked or DockState.Stored) || s.Landed) no = $"{s.Name} is not berthed at a station. Only a ship in a bay or in storage can be sent for";
        else if (s.DockedAt == to) no = $"{s.Name} is here already"; else if (Site(to) is not { Ground: "" } here || Site(s.DockedAt) is not { Ground: "" }) no = "Ferry pilots fly only between stations in orbit";
        else if (Clamped(s)) no = $"{p.Loan.Lender} holds the clamps on {s.Name}"; else if (Refused(p)) no = $"Service refused. {p.Loan.Lender} has flagged this account"; else if (ConvoyOf(s) != null) no = $"{s.Name} is in a convoy";
        else if (People.Any(q => q.Frame == s.Id || RoomOf(q).ship == s)) no = $"Somebody is aboard {s.Name}";
        else if (Ships.Count(x => x.Ferry != null && x.Owner == p.Id && !x.Destroyed) >= FerriesEach) no = $"{FerriesEach} ferries at once is the most the pilots' office takes from one captain";
        else if (s.Hull < FerryFit) no = $"The pilot will not take {s.Name} with her hull at {s.Hull:0}%";
        else if (!s.D("flight").Powered || !s.D("drive").Powered) no = $"{s.Name}'s {(s.D("flight").Powered ? "jump drive" : "flight controls")} have no power";
        else if (Barred(p, here) is { } bar) no = bar;
        if (no != null) { why = no; return null; }
        var q = new SendQuote { Ship = s!.Id, From = s.DockedAt, To = to! }; string a = s.SysId, b = StarSystem.SystemOf(to!); double fuel = FerryCruise;
        if (a != b)
        {
            if (Stars.Get(a) is not { } sa || Stars.Get(b) is not { } sb) { why = "No course to here"; return null; } if (sa.To(sb) > FerryReach) { why = $"{StarOf(a).Name} is too far for a ferry pilot: {sa.To(sb):0} ly"; return null; }
            var legs = JumpDrive.Route(Stars, a, b, JumpDrive.Mass(s) + (s.FuelMax - s.Fuel) * JumpDrive.FuelTonnes, false, s.Drive, s.FuelMax, s.FuelMax, s.JumpBurn);
            if (legs == null || legs.Count == 0) { why = $"{s.Name} cannot reach here from {StarOf(a).Name}"; return null; }
            fuel += legs.Sum(l => l.Fuel + FerryCruise); q.Jumps = legs.Count; q.Ly = legs.Sum(l => l.Ly);
        }
        q.Fuel = (int)Math.Ceiling(Math.Max(0, fuel)); q.FuelCost = q.Fuel * FuelAt(p, s.DockedAt); q.Fee = FerryBase + FerryJump * q.Jumps; q.Price = q.Fee + q.FuelCost; q.Time = FerryOut + FerryLeg * q.Jumps + FerryIn;
        if (p.Credits < q.Price) why = $"Not enough credits ({q.Price:#,0} needed)"; return q;
    }
    /// <summary>Pays for a ferry and sets her going: the fuel for the trip put in her tanks where she is, the pilot aboard.</summary>
    void SendHere(Player p, string ship)
    {
        var s = Fleet(p).FirstOrDefault(x => x.Id == ship); var q = QuoteSend(p, s, out var why); if (q == null || why != "") { Tell(p, why); return; }
        p.Credits -= q.Price; Event("cash", p.Id, 1); s!.Fuel = Math.Min(s.FuelMax, s.Fuel + q.Fuel); s.Air = s.AirMax; s.Water = s.WaterMax; s.CpuControl = false;
        s.Ferry = new() { From = q.From, To = q.To, Sys = StarSystem.SystemOf(q.To), At = s.SysId, Fee = q.Fee, Fuel = q.Fuel, Price = q.Price, Jumps = q.Jumps, Started = Now, Eta = Now + q.Time };
        s.Note(Now, $"Ferry pilot aboard at {NameOf(q.From)}, bound for {NameOf(q.To)}"); Tell(p, $"A ferry pilot is bringing {s.Name} from {Placed(q.From)}{(q.Jumps > 0 ? $", {q.Jumps} jump{(q.Jumps == 1 ? "" : "s")}" : "")}. About {Left(q.Time)}. {q.Price:#,0} cr paid");
    }
    /// <summary>The owner calls a ferry off. Before she has left her bay the pilot's fee comes back (the fuel stays in her tanks); after, the pilot puts her in at the nearest station that will have her.</summary>
    void CallOff(Player p, string ship)
    {
        if (Fleet(p).FirstOrDefault(x => x.Id == ship) is not { Ferry: { } f } s) return;
        if (!f.Left) { s.Ferry = null; p.Credits += f.Fee; Event("cash", p.Id, 1); if (s.Queued != "" && s.Dock == DockState.Stored) s.Queued = ""; s.Note(Now, "Ferry called off"); Tell(p, $"Ferry called off. {s.Name} stays at {NameOf(s.DockedAt)}; the pilot's {f.Fee:#,0} cr is refunded"); return; }
        if (!f.PutIn) { var was = SysHere; Enter(s.SysId); PutIn(s, f, "called off by her owner"); Enter(was); }
    }
    /// <summary>A place with its system's name when that is not the player's.</summary>
    string Placed(string id) { var st = Site(id); var sys = StarSystem.SystemOf(id); return st == null ? id : sys == SysHere ? st.Name : $"{st.Name}, {StarOf(sys).Name}"; }

    /// <summary>The systems ferries keep running: those of ferrying ships whose owners are here.</summary>
    readonly HashSet<string> _ferrySys = new();
    /// <summary>Once a second on the server: each ferry taken a step. The autopilots fly her; this sets them going, notices when she is in, hit, refused or stuck, and ends it.</summary>
    void Ferries()
    {
        _ferrySys.Clear(); if (Mirror) return; var was = SysHere;
        foreach (var s in Ships)
        {
            if (s.Ferry is not { } f) continue; var p = Who(s.Owner); if (p == null || s.Destroyed) { s.Ferry = null; continue; } if (!p.Online) continue; _ferrySys.Add(s.SysId); if (!Ticking(s.SysId)) continue; Enter(s.SysId);
            if (s.Dock is DockState.Docked or DockState.Stored && s.DockedAt == f.To) { Done(p, s, f); continue; }
            if (s.Dock is DockState.Docked or DockState.Stored && f.Left && s.JumpFill == 0) { f.To = s.DockedAt; f.PutIn = true; if (f.Why == "") f.Why = "she was docked elsewhere"; Done(p, s, f); continue; }
            if (s.SysId != f.At) { f.At = s.SysId; f.Hops++; f.Tries = 0; f.Eta = Now + Math.Max(0, f.Jumps - f.Hops) * FerryLeg + FerryIn; }
            if (s.Dock == DockState.Stored) { if (s.Queued == "") { s.Queued = s.DockedAt; s.QueuedAt = Now; Assign(s.DockedAt); } continue; }
            if (s.Dock == DockState.Docked)
            {
                if (s.JumpFill != 0 || s.Venting) continue; if (People.Any(q => q.Frame == s.Id || RoomOf(q).ship == s)) continue;   /* the pilot waits for them to get off */
                if (Clamped(s)) { Abandon(p, s, $"{p.Loan.Lender} has locked her clamps"); continue; }
                Launch(s); if (!s.Venting) { if (++f.Tries > 30) Abandon(p, s, "she could not be launched"); } else f.Tries = 0; continue;
            }
            if (s.Dock != DockState.Free) continue; f.Left = true;
            if (s.Landed) { Abandon(p, s, "she was set down"); continue; }
            if (People.Any(q => q.Frame == s.Id)) { Abandon(p, s, $"{People.First(q => q.Frame == s.Id).Name} is aboard. The pilot hands her over"); SetAutopilot(s, 0); continue; }
            if (Now - s.HitAt < 2 && Now - f.Told > 60) { f.Told = Now; Tell(p, $"{s.Name} is under fire in the {StarOf(s.SysId).Name} system. The ferry pilot does not fight; he flies on"); }
            if (!f.PutIn && s.Hull < FerryBail) { PutIn(s, f, $"she was hit hard, hull at {s.Hull:0}%"); continue; }
            if (s.Jumping > 0 || s.JumpFill != 0 || s.Super == Sc.Charging) continue; s.CpuControl = false;
            if (s.SysId != f.Sys)
            {
                if (s.Autopilot == 5 && s.JumpDest == f.Sys) continue; if (++f.Tries > 4) { PutIn(s, f, CantJump(s) is { } cj ? cj.ToLower() : "the course could not be flown"); continue; }
                s.Target = ""; s.Cleared = false; s.Follow = ""; s.SetJump(f.Sys); SetAutopilot(s, 5); continue;
            }
            if (!f.PutIn && Site(f.To) is { } dest && Barred(p, dest) is { } no) { PutIn(s, f, no); continue; }
            if (s.Autopilot == 2 && s.Target == f.To) continue; if (++f.Tries > 6) { if (f.PutIn) Abandon(p, s, $"she could not get into {NameOf(f.To)}"); else PutIn(s, f, $"she could not get into {NameOf(f.To)}"); continue; }
            s.SetJump(""); s.Target = f.To; s.Cleared = false; SetAutopilot(s, 2);
        }
        Enter(was);
    }
    /// <summary>Something went wrong on the way: the pilot takes her to the nearest station in this system that will have her (not the one bound for, if that refused her), and leaves her there. With none, he leaves her holding where she is.</summary>
    void PutIn(Ship s, Ferry f, string why)
    {
        var p = Who(s.Owner)!; var st = Sys.Sites.Where(x => x.Def == "station" && x.Ground == "" && SiteNow.ContainsKey(x.Id) && Barred(p, x) == null && !(x.Id == f.To && why.Contains("clearance"))).MinBy(x => (SiteNow[x.Id].pos - s.Pos).LengthSq);
        if (st == null) { Abandon(p, s, why + ". No station here will have her"); return; }
        f.PutIn = true; f.Why = why; f.To = st.Id; f.Sys = Sys.Id; f.Tries = 0; s.SetJump(""); s.Target = st.Id; s.Cleared = false; if (s.Dock == DockState.Free && !s.Landed && s.Jumping == 0) SetAutopilot(s, 2);
        Tell(p, $"{s.Name}: the ferry pilot is putting in at {Placed(st.Id)}: {why}");
    }
    /// <summary>The ferry over with her where she is: holding position if she is out in space.</summary>
    void Abandon(Player p, Ship s, string why)
    {
        s.Ferry = null; s.SetJump(""); if (s.Dock == DockState.Free && !s.Landed && s.Autopilot != 0) SetAutopilot(s, 3); s.Note(Now, $"Ferry ended: {why}");
        Tell(p, $"{s.Name}: the ferry is over ({why}). She is {(s.Dock == DockState.Free ? $"in the {StarOf(s.SysId).Name} system" : $"at {Placed(s.DockedAt)}")}");
    }
    /// <summary>She is in: the ferry is over.</summary>
    void Done(Player p, Ship s, Ferry f)
    {
        s.Ferry = null; s.Note(Now, f.PutIn ? $"Ferry pilot put her in at {NameOf(s.DockedAt)}: {f.Why}" : $"Brought by a ferry pilot to {NameOf(s.DockedAt)}");
        var where = s.Dock == DockState.Docked ? BayOf(s).Name.ToLower() : "storage below";
        Tell(p, f.PutIn ? $"{s.Name} is in at {Placed(s.DockedAt)}, {where}. The ferry pilot left her there: {f.Why}" : $"{s.Name} is in at {Placed(s.DockedAt)}, {where}. The ferry pilot left her keys at the berth desk");
    }
    /// <summary>When a ferry is reckoned to bring her in, seconds from now; 0 once overdue.</summary>
    public double FerryLeft(Ship s) => s.Ferry is { } f ? Math.Max(0, f.Eta - Now) : 0;
}
