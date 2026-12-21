namespace ColdBlack.Sim;

/// <summary>On foot and on wheels in a city: its buildings are solid, as boxes in the frame of whoever is near them, and people in it are measured from the middle of the district they are in, a frame whose axes run along the streets.</summary>
public partial class World
{
    /// <summary>The city a direction from a body's centre (body axes) is in, or null.</summary>
    public City? CityAt(int body, D3 n, double pad = 0) { foreach (var c in Sys.Bodies[body].Land.Cities) if (c.Near(n, pad)) return c; return null; }
    /// <summary>A point in a frame on or near a body's ground as a direction from the body's centre, in the body's axes; with the body, or -1.</summary>
    (int body, D3 n) GroundDir(string frame, D3 l) { int i = GroundBody(frame); if (i < 0) return (-1, D3.Zero); var (fp, _, fr, _) = FramePose(frame); return (i, (BodyRot(i, BodyAt).Inv() * (fp + fr * l - BodyNow[i])).Norm()); }
    /// <summary>The district frame somebody at a point of a ground frame should be in, if they are in a city: null outside every city, and near a port, whose own ground frame they are in.</summary>
    string? CityFrame(string frame, D3 l)
    {
        if (OutpostIn(frame) is { } os && Sys.CityOf(os.Id) != null && l.With(1, 0).Length < 320) return null; var (i, n) = GroundDir(frame, l); if (i < 0 || CityAt(i, n, 400) is not { } c) return null; var (x, z) = c.Plane(n); return c.Frame(x, z);
    }
    readonly List<Building> _bl = new();
    /// <summary>The buildings near a point of a ground frame, as boxes in its axes.</summary>
    void CityWalls(string frame, D3 at, double r)
    {
        var (i, n) = GroundDir(frame, at); if (i < 0) return; var land = Sys.Bodies[i].Land; if (land.Cities.Count == 0) return; var q = Box.At(at, r * 2, r * 2, r * 2);
        foreach (var c in land.Cities) { if (!c.Near(n, r + 60)) continue; var (x, z) = c.Plane(n); _bl.Clear(); land.BuildingsNear(c, x, z, r + 1, _bl); foreach (var b in _bl) { var box = BuildingBox(frame, c, b); if (box.Hits(q)) _near.Add(box); } if (c.Sealed) GlassWalls(frame, c, x, z, r, q); }
    }
    /// <summary>A building as a box in a ground frame's axes: round its eight corners, so it is exact in a district frame and a little large in one turned from the streets.</summary>
    public Box BuildingBox(string frame, City c, Building b)
    {
        var (fp, _, fr, _) = FramePose(frame); var rot = BodyRot(c.Body, BodyAt); var c0 = BodyNow[c.Body]; var inv = fr.Inv(); var nb = c.Dir(b.X, b.Z); var ex = (c.X - nb * c.X.Dot(nb)).Norm(); var ez = (c.Z - nb * c.Z.Dot(nb)).Norm();
        D3 lo = new(double.MaxValue, double.MaxValue, double.MaxValue), hi = -lo;
        foreach (var h in new[] { b.Base, b.Top }) for (int k = 0; k < 4; k++) { var p = nb * (c.Land.R + h) + ex * ((k & 1) == 0 ? -b.A : b.A) + ez * ((k & 2) == 0 ? -b.B : b.B); var l = inv * (c0 + rot * p - fp); lo = new(Math.Min(lo.X, l.X), Math.Min(lo.Y, l.Y), Math.Min(lo.Z, l.Z)); hi = new(Math.Max(hi.X, l.X), Math.Max(hi.Y, l.Y), Math.Max(hi.Z, l.Z)); }
        return new(lo, hi);
    }
}
