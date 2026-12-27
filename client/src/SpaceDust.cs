using Godot;
namespace ColdBlack.Client;

/// <summary>Space dust round the eye (shaders/dust.gdshader): motes fixed in the local frame that slide past at the ship's speed and streak along it, so even a steady cruise feels like going somewhere. In supercruise the motes go by at a capped speed that rises with the drive's.</summary>
public partial class SpaceDust : MeshInstance3D
{
    /// <summary>Motes, and the side of the box they wrap round in, m.</summary>
    const int N = 1000; const float Cell = 160;
    readonly ShaderMaterial _m = new() { Shader = Mats.Sh("dust") };
    double _ox, _oy, _oz; float _amount;

    public SpaceDust()
    {
        var rng = new RandomNumberGenerator { Seed = 7 }; var v = new Vector3[N * 4]; var c = new Color[N * 4]; var uv = new Vector2[N * 4]; var ix = new int[N * 6];
        for (int i = 0; i < N; i++)
        {
            var at = new Color(rng.Randf(), rng.Randf(), rng.Randf(), rng.Randf() * rng.Randf());   /* where in the box, and how bright (mostly faint) */
            for (int k = 0; k < 4; k++) { c[i * 4 + k] = at; uv[i * 4 + k] = new(k & 1, k >> 1); }
            int b = i * 4; ix[i * 6] = b; ix[i * 6 + 1] = b + 1; ix[i * 6 + 2] = b + 2; ix[i * 6 + 3] = b + 1; ix[i * 6 + 4] = b + 3; ix[i * 6 + 5] = b + 2;
        }
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v; a[(int)Mesh.ArrayType.Color] = c; a[(int)Mesh.ArrayType.TexUV] = uv; a[(int)Mesh.ArrayType.Index] = ix;
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); m.CustomAabb = new Aabb(new Vector3(-1, -1, -1) * Cell, Vector3.One * Cell * 2); Mesh = m;
        MaterialOverride = _m; CastShadow = ShadowCastingSetting.Off; _m.SetShaderParameter("cell", Cell);
    }

    /// <summary>The hull the dust keeps out of: her axes in the drawn world, and her box in them.</summary>
    public void Hull(Transform3D at, Vector3 mid, Vector3 half) { _m.SetShaderParameter("hull", at.AffineInverse()); _m.SetShaderParameter("hull_mid", mid); _m.SetShaderParameter("hull_half", half); }
    /// <summary>Each frame: where the eye is (render axes), its velocity through the local frame in render axes, m/s, and whether the dust shows. In supercruise, sc is the drive's speed.</summary>
    public void Step(Vector3 eye, Vector3 vel, bool show, double sc, float dt)
    {
        if (sc > 0 && vel.LengthSquared() > 1e-6f) vel = vel.Normalized() * (float)Math.Min(900, 260 + 120 * Math.Log10(sc / 1000 + 1));   /* the real speed would be noise: a quick, steady stream instead */
        else if (vel.Length() > 1500) vel = vel.Normalized() * 1500;
        _amount = Mathf.MoveToward(_amount, show ? Mathf.Clamp(0.45f + vel.Length() / 400, 0, 1) : 0, dt * 2); Visible = _amount > 0.01f; if (!Visible) return;
        _ox = (_ox + vel.X * dt) % Cell; _oy = (_oy + vel.Y * dt) % Cell; _oz = (_oz + vel.Z * dt) % Cell;
        Position = eye; _m.SetShaderParameter("offset", new Vector3((float)_ox, (float)_oy, (float)_oz)); _m.SetShaderParameter("vel", vel); _m.SetShaderParameter("amount", _amount);
    }
}
