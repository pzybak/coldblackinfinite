using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The inside of the walls round every way between two rooms. Each room is a model of its own and ends at its walls, and a door frame lines only its own half of the wall: where the room beyond has no frame, one looked out of the station through the other half.</summary>
public static class Linings
{
    /// <summary>How far behind the opening's own edge the lining stands, so that a frame a room does have covers it and the two never share a plane.</summary>
    const float Back = 0.018f, End = 0.006f;
    public static void Build(Node3D to, StructureDef d, int halls, IEnumerable<Box> more)
    {
        var k = new Kit(); var m = Models.Mat("paint_dark");
        foreach (var (b, bay) in d.Doors.Where(x => x.A >= 0 && x.B >= 0 && Math.Min(x.A, x.B) < halls).Select(x => (x.Box, Math.Max(x.A, x.B) >= halls)).Concat(more.Select(x => (x, false))))
        {
            bool alongX = b.Size.X > b.Size.Z; float x0 = (float)b.Min.X, x1 = (float)b.Max.X, y0 = (float)b.Min.Y, y1 = (float)b.Max.Y, z0 = (float)b.Min.Z, z1 = (float)b.Max.Z; const float side = 0.16f, over = 0.36f, under = 0.12f;
            /* u runs across the opening, v through the wall */
            void Put(float u0, float u1, float a, float c) { float v0 = (alongX ? z0 : x0) + End, v1 = (alongX ? z1 : x1) - End; if (alongX) k.B(u0, u1, a, c, v0, v1, m); else k.B(v0, v1, a, c, u0, u1, m); }
            float p = alongX ? x0 : z0, q = alongX ? x1 : z1; Put(p - Back, q + Back, y0 - under, y0 - Back); if (bay) continue;   /* a bay's door has its own frame, and wants only the sill */
            Put(p - side, p - Back, y0 - under, y1 + over); Put(q + Back, q + side, y0 - under, y1 + over); Put(p - Back, q + Back, y1 + Back, y1 + over);
        }
        k.Build(to);
    }
}
