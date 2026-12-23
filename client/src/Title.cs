using ColdBlack.Sim;
using Godot;
namespace ColdBlack.Client;

/// <summary>The ship's title once nothing is owed on it: a printed sheet, and naming her. The credit office is TermCredit.cs.</summary>
public partial class Ui
{
    string _newName = "";
    /// <summary>A printed sheet: the ship, its owner, and the lender's claim on it struck out.</summary>
    public void Title()
    {
        if ((W.ShipAt(P) ?? W.Mine(P)) is not { } ship) return; _newName = ship.Name;
        Show("title", "", 762, 590, () =>
        {
            var d = P.Loan; Draw_(_body, 716, 430, x =>
            {
                Color paper = new("cfc6ae"), ink = new("24211b"), soft = new("6f6653"), stamp = new(0.55f, 0.13f, 0.1f, 0.82f); x.R(0, 0, x.W, x.H, paper); x.R(0, 0, x.W, 74, new("24303a")); x.T(Type.Bold, "Certificate of title", 34, 48, 34, paper); x.T(Type.Text, "Concord Authority, ship registry", x.W - 34, 46, 20, new("a9b3ae"), 1);
                float y = 118; void Line(string k, string v, int size = 26) { x.T(Type.Text, k, 34, y, 19, soft); x.T(Type.Bold, v, 210, y + 2, Pen.Fit(Type.Bold, v, x.W - 250, size), ink); x.Ln(34, y + 15, x.W - 34, y + 15, new("a69c82"), 1); y += 50; }
                Line("Ship", _newName.Trim() == "" ? ship.Name : World.Clean(_newName), 32); Line("Class and hull", "Kestrel, TSW-4471"); Line("Owner", P.Name); Line("Released by", d.Lender); Line("Date", $"Day {(int)(d.Released / 86400) + 1}");
                x.T(Type.Text, "No party holds a claim on this ship. Its owner may fly it anywhere and carry anything the law of the place allows.", 34, 396, Pen.Fit(Type.Text, "No party holds a claim on this ship. Its owner may fly it anywhere and carry anything the law of the place allows.", x.W - 68, 20), ink);
                x.DrawSetTransform(new(x.W - 150, 292), -0.16f); x.Box(-112, -44, 224, 88, stamp, 4); x.Box(-104, -36, 208, 72, stamp, 1.5f); x.T(Type.Bold, "PAID IN FULL", 0, 12, 34, stamp, 0); x.DrawSetTransform(Vector2.Zero);
            });
            Space(6); if (W.MayName(P)) { var r = Row(); Field(r, "Name the ship", _newName, t => _newName = t, 320, 24).TextSubmitted += _ => Sign(); B(r, "Register", Sign); } else Para(_body, "Any credit office will register another name.", Dim, 14);
            Done();
        });
        void Sign() { if (_newName.Trim() != "") M.Send(new CTrade("name", _newName)); Close(); }
    }
}
