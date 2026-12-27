namespace ColdBlack.Sim;

/// <summary>The voice of the first hours. The player signed for a worn ship at the lender's office and rode out with it asleep, to save the fare, while a freight tug towed it. The tow let go short of the station. Their loan officer finds them on the radio and talks them through the terms of the loan, because a dead debtor is a bad quarter. Once the debt is paid the officer goes quiet for good.</summary>
public partial class World
{
    static readonly string[] OfficerFirst = { "Ines", "Marek", "Odile", "Teodor", "Sabine", "Rafe", "Halina", "Jun", "Corin", "Petra", "Anselm", "Mireille", "Dov", "Ysolde" }, OfficerLast = { "Varga", "Okonkwo-Hale", "Strand", "Mellis", "Dacosta", "Rook", "Brannigan", "Sato", "Kerr", "Lindqvist", "Abara", "Fennimore", "Quill", "Hollis" };
    /// <summary>Somebody at the lender with a name, the same one every time for a player.</summary>
    public static string OfficerOf(Player p) { if (p.Loan.Officer != "") return p.Loan.Officer; var h = Rng.Hash(17, p.Id + p.Key); return $"{OfficerFirst[h % (ulong)OfficerFirst.Length]} {OfficerLast[(h / 31) % (ulong)OfficerLast.Length]}"; }
    /// <summary>Speaks to one player on the radio: who is talking, a new line, the words.</summary>
    void Radio(Player p, string text) => Event("radio", p.Id, 0, $"{p.Loan.Officer}, {p.Loan.Lender}\n{text}");
    /// <summary>Lines wait their turn, spaced by how long they take to read.</summary>
    void Say(Player p, params string[] lines) { foreach (var l in lines) p.RadioQ.Enqueue(l); }
    /// <summary>A beat of the script, said once.</summary>
    bool Beat(Player p, string id, params string[] lines) { if (!p.Loan.Said.Add(id)) return false; Say(p, lines); return true; }
    /// <summary>A step of the walk-through, said once. A player who moves fast has left whatever was still waiting to be said behind, so that is dropped and this comes next.</summary>
    bool Step(Player p, string id, params string[] lines) { if (!p.Loan.Said.Add(id)) return false; p.RadioQ.Clear(); p.RadioAt = Math.Min(p.RadioAt, Now + 0.8); Say(p, lines); return true; }

    /// <summary>Every second: what the officer has to say to each player, and the next line of whatever they are saying.</summary>
    void Brief()
    {
        if (Mirror) return;
        foreach (var p in People)
        {
            Enter(SysOf(p)); var d = p.Loan; if (d.Officer == "") d.Officer = OfficerOf(p); if (!p.Listening) continue;
            if (p.RadioQ.Count > 0 && Now >= p.RadioAt) { var l = p.RadioQ.Dequeue(); Radio(p, l); p.RadioAt = Now + 1.6 + l.Length / 15.0; }
            if (!p.Dead && p.Seated && Mine(p) is { Landed: false } gs && Over(gs.Pos) is >= 0 and var gi) Beat(p, "ground", $"You're low over {Sys.Bodies[gi].Name}. Before you put my collateral into it:",
                "Easiest is four. The set-down autopilot kills your speed, finds flat ground and lands her.", "By hand: assist on, throttle back until she stops sliding across the ground, gear down with G, and touch down slower than two metres a second.");
            if (!d.Said.Contains("cover") && p.RadioQ.Count == 0) CoverTalk(p);   /* insurance, once: sim/Cover.cs */
            if (d.Debt <= 0 && d.Said.Contains("free") || p.Dead || p.Asleep) continue;
            var s = Mine(p); if (s == null) continue; var st = Site(d.Station)?.Name ?? "the station"; var (rs, room) = RoomOf(p);
            if (d.Debt <= 0) { if (d.Starter) Beat(p, "free", "Paid in full. I've signed the title over. She's yours, and so is everything that goes wrong with her.", "Give her a better name than Kestrel. Then go wherever you like. Don't call me. I'll be busy with the next one."); continue; }
            if (!d.Starter) { if (d.Missed > 0) Beat(p, $"missed{d.Missed}/{d.Ship}", d.Missed switch { 1 => $"You missed a payment on {(Ship_(d.Ship) ?? s).Name}. There's a fee on it now.", 2 => "Two missed. Stations won't serve you until you're square, though they'll still buy what you sell, and the money comes to me.", _ => $"You're in default. Wherever {(Ship_(d.Ship) ?? s).Name} docks they'll clamp her for us. If you can't pay, come to the credit office and I'll find you a supervised run." }); continue; }   /* a financed ship: no terms, no walk-through */
            bool fresh = !d.Shown.Contains("dock");
            if (fresh && Now - p.Joined < 3600 * 6)
            {
                if (d.Shown.Count == 0 && Beat(p, "wake", $"Kestrel, Kestrel, this is {d.Lender} accounts. Do you read.", $"There you are. {d.Officer}, your loan officer. Stay still a moment. You'll be groggy, and it's cold.",
                    "The tug let go of you forty minutes ago. Their pilot says the coupling failed. Their insurer says you were never coupled. That's my problem, not yours.",
                    "Something holed your hold on the way out. It's been open to space for forty minutes. The door sealed itself, so you still have air where you are. And the yard put your heater on the habitat circuit for the tow. It got cold, the heater pulled too hard, and the breaker went. No breaker, no gravity.",
                    $"You are forty-eight thousand credits of my quarter, so let's keep you breathing. Engineering is aft, past the corridor. Push off the walls. Gently.")) p.RadioAt = Now + 1.5;
                if (!s.GravityOn)
                {
                    if (rs == s && room == s.Def.Engine) Beat(p, "eng", "The panel on the wall. Find the plug marked HEATER. It's on HAB. Pull it, put it in LIFE or SPARE, then reset breaker three.");
                    if (p.CarriedPlug != "") Step(p, "plug", "That's it. Any socket on LIFE or SPARE. Then breaker three.");
                }
                else if (Step(p, "grav", "Feel that? That's the floor. Mind your knees.", s.Faults.Any(f => f.Kind == "breach") ? "Now the hold. There's nothing in there to breathe, so suit first. It's in the airlock, in the locker." : "Now your hold. Check it's holding air.")) { }
                if (d.Said.Contains("grav") && p.SuitOn && s.Faults.Any(f => f.Kind == "breach")) Step(p, "suited", "Good. Aft, through Engineering. You'll have to force the hold door, and your air goes in with you, so hold on to something. It shuts itself behind you. There's a patch in your pack. Take it in hand and hold it on the hole.");
                if (d.Said.Contains("grav") && !s.Faults.Any(f => f.Kind == "breach")) { if (Step(p, "patched", "Patched. Not finished. The hold's air is shut off at the valve, and that door will keep sealing itself until there's air behind it. Life support, the red wheel marked for the hold. Open it, and I'll count the leak as sealed.")) { } }
                if (d.Said.Contains("patched") && s.Rooms[s.Def.HoldRoom].Valve > 0) Step(p, "valve", $"Good. Now bring her in. Pilot seat, forward. The map's on {{key:map}}. Pick {st} and press {{key:dockauto}}. She'll fly herself in and dock.");
                if (p.Seated && rs == s) Step(p, "seat", "Leave the throttle alone. Two, and the autopilot brings you in and docks you. One only takes you there.");
                if (Now - p.RadioAt > 200 && p.RadioQ.Count == 0 && Now - p.Joined > 60) { p.RadioAt = Now; Say(p, "Still with me? " + Objective(p)); }
            }
            if (s.Dock == DockState.Docked && d.Shown.Contains("dock"))
                Beat(p, "docked", $"{st}. You made it, and so did my collateral.", $"Your contract has ten terms. Each one you show me takes {Allowance:#,0} off what you owe. You've met {d.Shown.Count} already without knowing it.", "The rest are on your contracts screen, {key:contracts}. The board in the concourse always has something to haul. Refuel before you leave. I'm at the credit office when you have money for me.");
            if (d.Missed > 0) Beat(p, "missed" + d.Missed, d.Missed switch { 1 => "You missed a payment. There's a fee on it now. Come and see me.", 2 => "Two missed. Stations won't serve you until you're square. I can't hold the board off forever.", _ => "You're in default. Dock anywhere and they'll clamp her for us. Pay me before that happens." });
        }
    }
    /// <summary>What the officer says when a term is met.</summary>
    static string Approve(string id) => id switch
    {
        "power" => "Gravity back. You'd be amazed how many sit there floating.", "hull" => "Hull's holding. Good.", "dock" => "Docked, and nothing scraped.", "fuel" => "Fuel, air, water. Cheap habits.",
        "job" => "Contract delivered and paid. The board likes a finished job.", "pay" => "Payment received. On time, too. I'll note that.", "trade" => "Bought in one place, sold in another. You'd be surprised how many never try.",
        "make" => "Made it yourself. That's a market's markup you kept.", "mine" => "Ore out of the rock with your own hands. Messy, isn't it.", "salvage" => "Stripped a derelict. Mind who else thinks it's theirs.", _ => "Noted."
    };
}
