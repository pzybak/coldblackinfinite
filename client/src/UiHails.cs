using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>An open hail at the sensor station: who hailed, what they ask and how long is left, and the answers (send credits, put cargo out of the hatch, stop for the police, or refuse).
/// And the ship's own hail on another player's ship (<c>sim/Holdups.cs</c>): a demand made from the contacts list, how long it has, and calling it off.</summary>
public partial class Ui
{
    void Hails(Ship s)
    {
        Demanding(s); if (ShipView.HailOn(W, s) is not { } lead) return; bool law = lead.Role is "police" or "navy", may = W.May(P, s.Owner); var c = law ? Violet : Red; var by = lead.Role == "" ? W.Who(lead.Owner) : null;
        Head("Hail"); var r = Row(); L(r, lead.Name + (by != null ? $", transponder reads {by.Name}" : ""), c, 18, true); L(r, $"{Math.Max(0, lead.Due - W.Now):0} s left", Amber, 16);
        Para(_body, lead.Role switch { "police" => "A patrol orders you to cut the drive and hold still to be searched. Fines owed are taken from the account, and banned goods are seized.", "navy" => "A navy flight orders you to stop and surrender. The fines are taken, and you are let go.", "scav" => $"Scavengers want {lead.Demand:#,0} credits' worth of cargo put out of the hatch, and are firing while they wait.", "" => $"Another pilot wants {lead.Demand:#,0} credits' worth of cargo put out of the hatch, or the credits sent across. What they do if you refuse is up to them.", _ => $"They want {lead.Demand:#,0} credits' worth of cargo put out of the hatch{(lead.TakesCredits ? ", or the credits sent across" : "")}, or they open fire." }, Ink, 14);
        var b = Row(); if (law) B(b, "Stop for inspection", () => M.Send(new CHail("submit")), may, 190);
        else { if (lead.TakesCredits) B(b, $"Send {lead.Demand:#,0} cr", () => M.Send(new CHail("pay")), may && P.Credits >= lead.Demand, 170); B(b, "Put cargo out", () => M.Send(new CHail("dump")), may && s.Cargo.Count > 0, 160); }
        B(b, "Refuse", () => M.Send(new CHail("refuse")), may, 110);
    }
    static readonly int[] DemandSteps = { 500, 1000, 2500, 5000, 10000, 25000 };
    /// <summary>The ship's own demand while it is open.</summary>
    void Demanding(Ship s)
    {
        if (s.Foe == "" || W.Ship_(s.Foe) is not { } mk || s.Role != "") return; bool may = W.May(P, s.Owner);
        if (s.Due > 0 && s.Stance == Stances.Hailing) { Head("Your demand"); var r = Row(); L(r, $"{mk.Name}: {s.Demand:#,0} cr in cargo or credits", Red, 17, true); L(r, $"{Math.Max(0, s.Due - W.Now):0} s left", Amber, 16); B(r, "Call it off", () => M.Send(new CHail("let")), may, 130); }
    }
    /// <summary>A demand button by another player's ship in hail on the contacts list.</summary>
    void DemandButton(HBoxContainer r, Ship s, Contact c, bool may)
    {
        if (c.Kind is not ("ship" or "wanted" or "hostile") || !W.PvpOn || W.Ship_(c.Id) is not { } t || t.Role != "" || W.Who(t.Owner) is not { } v || v == P || c.Dist > World.DemandReach) return;
        B(r, "Demand", () => DemandPage(c.Id), may && !(s.Due > 0 && s.Stance == Stances.Hailing), 100);
    }
    /// <summary>What to ask of another player's ship: credits' worth of cargo out of the hatch, or the credits sent across, with the same countdown a pirate crew gives.</summary>
    void DemandPage(string id) => Show("demand", "Demand", 760, 380, () =>
    {
        if (W.Ship_(id) is not { } t || W.Who(t.Owner) is not { } v) { Para(_body, "Nobody there.", Ink, 15); Done(); return; } var s = Aboard; var law = s == null ? "" : W.SpaceLaw(t).faction;
        Para(_body, $"Hail {t.Name}, transponder {v.Name}: cut the drive, and put cargo worth what you ask out of the hatch or send the credits across. They have {World.PirateWait:0} seconds. What you do if they refuse or run is your call.", Ink, 15);
        Para(_body, law != "" ? $"This is {Civ.Of(law).Short}'s space. Demanding cargo here is extortion: a fine of about {Cr(World.ExtortFine * Civ.Of(law).Law.Fines)}, and firing on her is assault." : "Nobody keeps law here. The demand still goes on the chart as piracy.", law != "" ? Red : Dim, 14);
        var r = Row(); foreach (var n in DemandSteps) B(r, Cr(n), () => { M.Send(new CHail("demand", id, n)); Sensors(); }, true, 100);
        B((Container)_foot, "Back", Sensors, true, 110);
    });
}
