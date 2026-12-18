using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The boat the people living in a wreck came out on: a Merlin moored a little way off the hulk with her running lights on and a lamp in the cabin.
/// It is only drawn, so it cannot be boarded or bumped into; it lies clear of the wreck's doors and the way in.</summary>
public static class Boat
{
    public static void Moor(Node3D wreck, World w, SiteDef site)
    {
        if (!w.HasDen(site.Id) || World.IsGround(site.Id)) return; var d = w.FrameDef(site.Id); if (d.Rooms.Count == 0) return; var r = new Rng(site.Seed ^ 0xB0A7UL);
        double x1 = d.Rooms.Max(q => q.Box.Max.X), y0 = d.Rooms.Min(q => q.Box.Min.Y), y1 = d.Rooms.Max(q => q.Box.Max.Y), z0 = d.Rooms.Min(q => q.Box.Min.Z), z1 = d.Rooms.Max(q => q.Box.Max.Z);
        var n = new Node3D { Name = "boat" }; wreck.AddChild(n); Models.Make("merlin_hull", n);   /* moored off the side away from the way in, which is from +x */
        n.Position = new Vector3(-(float)x1 - 26, (float)((y0 + y1) / 2 + r.Range(-3, 5)), (float)r.Range(z0, z1)); n.Rotation = new Vector3((float)r.Range(-0.12, 0.12), (float)r.Range(-0.5, 0.5) + Mathf.Pi * 0.5f, (float)r.Range(-0.2, 0.2));
        foreach (var (at, c) in new[] { (new Vector3(-3.1f, 1.4f, 1.5f), new Color(1, 0.15f, 0.1f)), (new Vector3(3.1f, 1.4f, 1.5f), new Color(0.2f, 1, 0.35f)), (new Vector3(0, 2.3f, -2), new Color(1, 0.8f, 0.55f)) })
            n.AddChild(new OmniLight3D { Position = at, LightColor = c, LightEnergy = c.G > 0.7f && c.R > 0.9f ? 0.6f : 1.6f, OmniRange = c.R > 0.9f && c.G > 0.7f ? 4 : 2.5f, ShadowEnabled = false });
    }
}
