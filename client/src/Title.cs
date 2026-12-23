using ColdBlack.Sim;
using Godot;
namespace ColdBlack.Client;

/// <summary>The loan at the credit office, and the ship's title once nothing is owed on it.</summary>
public partial class Ui
{
    void Finance() => Show("finance", "Account", P.Loan.Debt <= 0 ? 640 : 960, P.Loan.Debt <= 0 ? (P.Civic.Fines.Count > 0 ? 460 : 280) : 630, () =>
    {
        var d = P.Loan; if (d.Debt <= 0) { Para(_body, "Nothing is owed on this account.", Ink, 17); var tr = Row(); if (d.Released >= 0) B(tr, "Read the title", Title); B(tr, "Ship insurance", Cover); Fines(_body); Done(); return; }
        var cols = Row(); cols.AddThemeConstantOverride("separation", 36); var a = new VBoxContainer { CustomMinimumSize = new(370, 0) }; cols.AddChild(a); var b = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; cols.AddChild(b);
        void R(string k, string v, Color? c = null) { var r = Row(a); L(r, k, Dim, 15, true); L(r, v, c, 16); }
        L(a, Cr(Math.Ceiling(d.Debt)), Ink, 30); Para(a, $"owed on the {W.Mine(P)?.Name ?? "ship"}", Dim, 15); a.AddChild(new HSeparator());
        R("Payment", $"{Cr(d.Payment)} every 24 h"); R("Next due in", World.Left(Math.Max(0, d.NextDue - W.Now))); if (d.Arrears > 0) R("Arrears", Cr(Math.Ceiling(d.Arrears)), Red); R("Standing", d.Standing, d.Missed > 0 ? Red : Green); R("You have", Cr(P.Credits), Amber); a.AddChild(new HSeparator());
        int due = (int)Math.Ceiling(d.Arrears > 0 ? d.Arrears : Math.Min(d.Payment, d.Debt)), all = (int)Math.Ceiling(d.Debt); if (due < all) B(a, d.Arrears > 0 ? $"Clear the arrears ({Cr(due)})" : $"Make a payment ({Cr(due)})", () => M.Send(new CTrade("pay", "", due)), P.Credits >= due);
        void All() => M.Send(new CTrade("pay", "", Math.Min(P.Credits, all)));
        if (P.Credits >= all) B(a, $"Pay it off ({Cr(all)})", All); else B(a, "Pay everything you have", () => Confirm("Pay it all?", $"{Cr(P.Credits)} goes to {d.Lender}. That leaves nothing for fuel.", () => { All(); Finance(); }, Finance), P.Credits > 0);
        B(a, "Ship insurance", Cover); Fines(a); Para(a, "One missed payment adds a penalty. Two, and stations refuse you service. Three, and the docking clamps stay shut.", Dim, 12);
        var h = Row(b); L(h, "Terms of the loan", Amber, 16, true); L(h, $"{d.Shown.Count} of {World.Terms.Length} met", Dim, 15); Para(b, $"The first time you do each of these, {Cr(World.Allowance)} comes off the debt. Any order will do.", Dim, 14);
        foreach (var t in World.Terms) { bool ok = d.Shown.Contains(t.Id); var r = Row(b); r.AddChild(new TextureRect { Texture = Box_(ok), StretchMode = TextureRect.StretchModeEnum.KeepCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter }); var l = L(r, t.Name, ok ? Dim : Ink, 15, true); l.TooltipText = t.How; l.MouseFilter = MouseFilterEnum.Stop; if (ok) L(r, "Done", Green, 14); }
        if (World.Terms.FirstOrDefault(t => !d.Shown.Contains(t.Id)) is { } n) { b.AddChild(new HSeparator()); Para(b, $"{n.Name}. {n.How}", Ink, 15); } Done();
    }, () => $"{P.Credits}{P.Loan.Debt}{P.Loan.Missed}{P.Loan.Shown.Count}{(int)(W.Now / 60)}{P.Civic.Fines.Count}", P.Loan.Lender);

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
