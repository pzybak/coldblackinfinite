using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A world's globe on the map, at its true size and turned as it really is: its ground from a small map baked in the background (the far sphere's own colours), lit from its star, with faint lines of latitude and longitude and a rim of air. A giant or a world not yet baked is drawn in its own colours.</summary>
public partial class MapGlobe : Control
{
    const string Code = @"shader_type canvas_item;
uniform sampler2D albedo : filter_linear, repeat_enable;
uniform bool has_map = false;
uniform vec3 base_a = vec3(0.6); uniform vec3 base_b = vec3(0.3);
uniform vec3 c0 = vec3(1,0,0); uniform vec3 c1 = vec3(0,1,0); uniform vec3 c2 = vec3(0,0,1);
uniform vec3 sun = vec3(0,0,1);
uniform float rim = 0.9; uniform float px = 0.01; uniform vec3 air_col = vec3(0.5,0.7,1.0); uniform float air = 0.0; uniform float bands = 0.0; uniform float grid = 0.12; uniform float seed = 0.0;
float h(vec2 p){ return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f); return mix(mix(h(i), h(i+vec2(1,0)), f.x), mix(h(i+vec2(0,1)), h(i+vec2(1,1)), f.x), f.y); }
void fragment(){
  vec2 p = (UV * 2.0 - 1.0) / rim; p.y = -p.y; float r = length(p);
  if (r > 1.0) { float d = r - 1.0; vec3 o = normalize(vec3(p, 0.0)); float lit = clamp(dot(o, sun) * 0.6 + 0.45, 0.0, 1.0); float a = air * exp(-d * 14.0) * lit * smoothstep(0.0, px * 2.0, d + px); COLOR = vec4(air_col, a * 0.8); } else {
  vec3 n = vec3(p, sqrt(max(0.0, 1.0 - r * r)));
  vec3 d = normalize(c0 * n.x + c1 * n.y + c2 * n.z);
  float th = acos(clamp(d.y, -1.0, 1.0)); float ph = atan(d.x, d.z);
  vec2 uv = vec2(ph / 6.2831853 + 0.5, th / 3.14159265);
  vec3 col;
  if (has_map) col = texture(albedo, uv).rgb;
  else { float k = noise(vec2(uv.x * 9.0 + seed, uv.y * 5.0)) * 0.6 + noise(vec2(uv.x * 23.0, uv.y * 13.0 + seed)) * 0.4; float b = bands > 0.0 ? 0.5 + 0.5 * sin(uv.y * bands * 6.2831853 + k * 2.4) : k; col = mix(base_b, base_a, b); }
  float l = dot(n, sun); float day = smoothstep(-0.12, 0.3, l); col *= 0.04 + 0.96 * day * (0.55 + 0.45 * max(l, 0.0));
  col *= mix(0.72, 1.0, n.z);
  float gl = 0.0; float a1 = abs(fract(th / 0.5236 + 0.5) - 0.5) * 0.5236, a2 = abs(fract(ph / 0.5236 + 0.5) - 0.5) * 0.5236 * sin(th);
  gl = max(1.0 - smoothstep(0.0, px * 1.4, a1), 1.0 - smoothstep(0.0, px * 1.4, a2)); col = mix(col, vec3(0.86, 0.88, 0.92), gl * grid * (0.25 + 0.75 * day));
  vec3 airy = air_col * air * pow(1.0 - n.z, 3.0) * (0.2 + 0.8 * day); col += airy * 0.6;
  COLOR = vec4(col, smoothstep(1.0, 1.0 - px * 1.5, r)); }
}";
    static Shader? _sh; ShaderMaterial _m = null!; int _body = -1;
    static readonly Dictionary<(string, int), Texture2D?> Maps = new(); static readonly System.Collections.Concurrent.ConcurrentQueue<((string, int) key, Image img)> Baked = new();
    public override void _Ready() { _sh ??= new Shader { Code = Code }; _m = new ShaderMaterial { Shader = _sh }; Material = _m; }
    public override void _Draw() => DrawRect(new Rect2(Vector2.Zero, Size), Colors.White);
    /// <summary>Puts the globe of body b at q on the view's screen, r pixels across its radius.</summary>
    public void Show(MapView v, Body b, Vector2 q, float r)
    {
        var w = v.U.M.W!; float pad = b.SurfaceP > 0 ? 1.08f : 1.01f, half = r * pad + 2; Position = q - new Vector2(half, half); Size = new Vector2(half, half) * 2; Visible = true; if (_m == null) return;
        if (_body != b.Id) { _body = b.Id; Colours(b); }
        var key = (w.SysHere, b.Id); if (!Maps.TryGetValue(key, out var tex) && b.Landable && b.Land != null) { Maps[key] = null; var bb = b; System.Threading.Tasks.Task.Run(() => { var (a, _) = GroundView.Bake(bb, 512, 256); Baked.Enqueue((key, a)); }); }
        while (Baked.TryDequeue(out var k)) Maps[k.key] = ImageTexture.CreateFromImage(k.img); Maps.TryGetValue(key, out tex);
        _m.SetShaderParameter("has_map", tex != null); if (tex != null) _m.SetShaderParameter("albedo", tex);
        var inv = w.BodyRot(b.Id, w.BodyAt).Inv(); Vector3 V(D3 x) { var y = inv * x; return new((float)y.X, (float)y.Y, (float)y.Z); }
        _m.SetShaderParameter("c0", V(v.R)); _m.SetShaderParameter("c1", V(v.Up_)); _m.SetShaderParameter("c2", V(-v.F));
        var s = (w.BodyNow[0] - w.BodyNow[b.Id]).Norm(); _m.SetShaderParameter("sun", new Vector3((float)s.Dot(v.R), (float)s.Dot(v.Up_), (float)-s.Dot(v.F)));
        _m.SetShaderParameter("rim", 1 / pad * r / (r + 2 / pad)); _m.SetShaderParameter("px", 1.2f / Math.Max(r, 1)); _m.SetShaderParameter("grid", r > 60 ? 0.13f : 0f); QueueRedraw();
    }
    void Colours(Body b)
    {
        var (a, c, bands) = b.Kind switch { BodyKind.Gas => ("efd6ac", "8a6a44", 7f), BodyKind.IceGiant => ("cdeaf2", "4f7f96", 5f), BodyKind.Ocean => ("6f9fd0", "1e3c64", 0f), BodyKind.Lava => ("e0703a", "3a1a12", 0f), BodyKind.Ice => ("e6eef4", "8aa0b0", 0f), BodyKind.Desert => ("d8b48a", "7a5a3a", 0f), _ => ("b0a89c", "4a4440", 0f) };
        _m.SetShaderParameter("base_a", V3(new Color(a))); _m.SetShaderParameter("base_b", V3(new Color(c))); _m.SetShaderParameter("bands", bands); _m.SetShaderParameter("seed", b.Seed % 97 * 0.37f);
        var ac = b.SurfaceP > 0 ? new Color((b.AirCol >> 16 & 255) / 255f, (b.AirCol >> 8 & 255) / 255f, (b.AirCol & 255) / 255f) : Colors.White; _m.SetShaderParameter("air_col", V3(ac)); _m.SetShaderParameter("air", b.SurfaceP > 0 ? (float)Math.Clamp(0.35 + Math.Log10(b.SurfaceP / 1e5 + 0.1) * 0.25, 0.15, 0.8) : 0f);
    }
    static Vector3 V3(Color c) => new(c.R, c.G, c.B);
}
