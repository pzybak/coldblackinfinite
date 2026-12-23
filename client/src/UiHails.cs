using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>An open hail at the sensor station: who hailed, what they ask and how long is left, and the answers (send credits, put cargo out of the hatch, stop for the police, or refuse).</summary>
public partial class Ui
{
    void Hails(Ship s)
    {
        if (ShipView.HailOn(W, s) is not { } lead) return; bool law = lead.Role is "police" or "navy", may = W.May(P, s.Owner); var c = law ? Violet : Red;
        Head("Hail"); var r = Row(); L(r, lead.Name, c, 18, true); L(r, $"{Math.Max(0, lead.Due - W.Now):0} s left", Amber, 16);
        Para(_body, lead.Role switch { "police" => "A patrol orders you to cut the drive and hold still to be searched. Fines owed are taken from the account, and banned goods are seized.", "navy" => "A navy flight orders you to stop and surrender. The fines are taken, and you are let go.", "scav" => $"Scavengers want {lead.Demand:#,0} credits' worth of cargo put out of the hatch, and are firing while they wait.", _ => $"They want {lead.Demand:#,0} credits' worth of cargo put out of the hatch{(lead.TakesCredits ? ", or the credits sent across" : "")}, or they open fire." }, Ink, 14);
        var b = Row(); if (law) B(b, "Stop for inspection", () => M.Send(new CHail("submit")), may, 190);
        else { if (lead.TakesCredits) B(b, $"Send {lead.Demand:#,0} cr", () => M.Send(new CHail("pay")), may && P.Credits >= lead.Demand, 170); B(b, "Put cargo out", () => M.Send(new CHail("dump")), may && s.Cargo.Count > 0, 160); }
        B(b, "Refuse", () => M.Send(new CHail("refuse")), may, 110);
    }
}
