using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The nav display while a course to another star is set: the next jump, its length and fuel against what the drive can do at the ship's mass, and what stands in the way.</summary>
public partial class ShipView
{
    bool DrawJump(Pen p)
    {
        if (S.JumpDest == "" && S.Jumping == 0) return false; var legs = _w.RouteOf(S); var hop = _w.Stars.Get(S.Jumping > 0 ? S.JumpHop : legs is { Count: > 0 } ? legs[0].To.Id : S.JumpDest); double mass = JumpDrive.Mass(S), range = JumpDrive.Range(S);
        p.R(20, 18, 62, 62, CViolet); p.Ic("pin", 28, 26, 46, new("04080b")); var name = hop?.Name ?? "?"; p.T(Type.Bold, name, 98, 48, Pen.Fit(Type.Bold, name, 480, 42), CInk); var (left, about) = legs == null ? (0, false) : _w.JumpsLeft(S); p.T(Type.Text, left > 1 ? $"jump 1 of {(about ? "about " : "")}{left:#,0} to {_w.Stars.Get(S.JumpDest)?.Name}" : "star system", 98, 78, 26, CDim);
        if (S.Jumping == 2) { p.T(Type.Bold, "BETWEEN THE STARS", 300, 200, 48, CViolet, 0); p.R(100, 236, 400, 14, new Color(CInk, 0.1f)); p.R(100, 236, 400 * (float)Math.Clamp(S.JumpT / JumpDrive.Transit, 0, 1), 14, CViolet); return true; }
        var leg = legs is { Count: > 0 } ? legs[0] : null; double ly = leg?.Ly ?? (hop == null ? 0 : _w.StarOf(S.SysId).To(hop)), fuel = leg?.Fuel ?? JumpDrive.Fuel(mass, ly) * S.JumpBurn;
        p.T(Type.Text, "DISTANCE", 22, 116, 22, CDim, -1, 2); p.T(Type.Bold, $"{ly:0.00}", 20, 186, 76, ly > range ? CRed : CInk); p.T(Type.Bold, "ly", 28 + Pen.Len(Type.Bold, $"{ly:0.00}", 76), 186, 34, CAmber);
        p.T(Type.Text, "RANGE AT " + $"{mass:0} T", 316, 116, 22, CDim, -1, 2); p.T(Type.Bold, $"{range:0.0} ly", 316, 160, 40, CInk);
        p.T(Type.Text, "FUEL FOR IT", 316, 198, 22, CDim, -1, 2); p.T(Type.Bold, $"{fuel:0} of {S.Fuel:0}", 316, 240, 40, fuel > S.Fuel ? CRed : CInk);
        string st; Color c; if (S.Jumping == 1) { st = $"CHARGING {S.JumpT / JumpDrive.Charge * 100:0}%"; c = CViolet; } else if (_w.CantJump(S) is { } why) { st = why.StartsWith("Inside") && _w.InWell(S) is { } wl ? $"IN THE WELL OF {wl.name.ToUpper()}" : why.ToUpper(); c = CAmber; } else { st = "READY TO JUMP"; c = CGreen; }
        p.R(22, 268, 556, 62, new Color(c, 0.14f)); p.R(22, 268, 6, 62, c); p.T(Type.Bold, st, 42, 311, Pen.Fit(Type.Bold, st, 520, 36), c); return true;
    }
}
