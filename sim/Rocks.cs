namespace ColdBlack.Sim;

/// <summary>One asteroid. Its outline is a distance from the centre for every direction, so the drawing and the collision use the same shape. Nothing on it reaches further out than R.</summary>
public sealed class Rock
{
    public readonly D3 Pos; public readonly double R; public readonly int Seed;
    readonly D3 _ax, _ay, _az; readonly double _sx, _sy, _sz; readonly (D3 n, double h)[] _cuts; readonly (D3 c, double cos, double a, double deep)[] _pits; readonly D3 _off; readonly List<D3> _seams = new();
    public Rock(D3 pos, double r, int seed)
    {
        Pos = pos; R = r; Seed = seed; var g = new Rng(Rng.Hash((ulong)seed, "rock")); D3 Dir() { while (true) { var v = new D3(g.Range(-1, 1), g.Range(-1, 1), g.Range(-1, 1)); var l = v.Length; if (l is > 0.1 and < 1) return v / l; } }
        _ax = Dir(); _ay = _ax.Perp(); _az = _ax.Cross(_ay); _sx = 1; _sy = g.Range(0.68, 0.92); _sz = g.Range(0.55, 0.8); _off = new(g.Range(0, 90), g.Range(0, 90), g.Range(0, 90));
        _cuts = new (D3, double)[8]; for (int i = 0; i < _cuts.Length; i++) _cuts[i] = (Dir(), g.Range(0.56, 0.84));
        _pits = new (D3, double, double, double)[7]; for (int i = 0; i < _pits.Length; i++) { double a = i == 0 ? g.Range(0.34, 0.52) : g.Range(0.09, 0.26); _pits[i] = (Dir(), DMath.Cos(a * 1.5), a, a * g.Range(0.16, 0.3)); }
    }
    /// <summary>Broken ground round an ore seam: a shallow hollow, so the ore sits in the rock and not on it.</summary>
    public void Seam(D3 dir) => _seams.Add(dir);
    public IReadOnlyList<D3> Seams => _seams;
    public double Surface(D3 d) => Surface(d, out _);
    /// <summary>How far out the rock reaches in direction d. low is 0 on ridges and 1 at the bottom of pits and cracks.</summary>
    public double Surface(D3 d, out double low)
    {
        double x = d.Dot(_ax) / _sx, y = d.Dot(_ay) / _sy, z = d.Dot(_az) / _sz, r = 0.93 / Math.Sqrt(x * x + y * y + z * z);
        foreach (var (n, h) in _cuts) { double c = d.Dot(n); if (c > 0.2) { double q = h / c, t = Math.Clamp(0.5 + 0.5 * (r - q) / 0.05, 0, 1); r = r + (q - r) * t - 0.05 * t * (1 - t); } }   // a smooth minimum: faces where pieces broke off
        double w = 0; foreach (var (c, cos, a, deep) in _pits) { double k = d.Dot(c); if (k < cos) continue; double t = DMath.Acos(Math.Min(1, k)) / a; double e = t < 1 ? (t * t - 1) * deep + 0.18 * deep * t * t : 0.18 * deep * DMath.Pow(Math.Max(0, 1 - (t - 1) * 2), 2); r += e; if (t < 1) w = Math.Max(w, 1 - t * t); }
        var p = d * 2.1 + _off; double big = Noise(p) - 0.5, mid = Math.Abs(Noise(p * 2.7) - 0.5) * 2; r += big * 0.16 + (mid - 0.5) * 0.045; r = Math.Min(r, 0.985) * R;
        var m = d * (R / 3.1) + _off; double a1 = Math.Abs(Noise(m) - 0.5) * 2, a2 = Noise(m * 3.3) - 0.5; r += (a1 - 0.5) * 0.7 + a2 * 0.28;
        low = Math.Clamp(w * 0.5 + (1 - mid) * 0.35 + (1 - a1) * 0.45 - 0.2 - a2 * 0.5, 0, 1);
        foreach (var s in _seams) { double k = d.Dot(s); if (k < 0.5) continue; double t = (d - s).Length * R / 1.75; if (t < 1) { double e = 1 - t * t; r -= 0.5 * e * e; low = Math.Max(low, e * 0.5); } }
        return Math.Min(r, R);
    }
    /// <summary>How far p is outside the rock, about, and which way is out.</summary>
    public (double gap, D3 n) Touch(D3 p)
    {
        var q = p - Pos; double l = q.Length; if (l < 0.5) return (-R * 0.5, D3.Up); const double e = 0.12; double F(D3 v) { var k = v.Length; return k - Surface(v / k); }
        double f = F(q); if (f > 4) return (f, q / l); var g = new D3(F(q + new D3(e, 0, 0)) - f, F(q + new D3(0, e, 0)) - f, F(q + new D3(0, 0, e)) - f) / e; double s = Math.Max(1, g.Length); return (f / s, g.Norm());
    }
    public D3 Normal(D3 d) => Touch(Pos + d * Surface(d)).n;
    static double Noise(D3 p)
    {
        double fx = Math.Floor(p.X), fy = Math.Floor(p.Y), fz = Math.Floor(p.Z); int x = (int)fx, y = (int)fy, z = (int)fz; double u = p.X - fx, v = p.Y - fy, w = p.Z - fz; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w);
        static double H(int x, int y, int z) { uint n = ((uint)x * 1597334673u) ^ ((uint)y * 3812015801u) ^ ((uint)z * 2798796415u); n = (n ^ (n >> 15)) * 2246822519u; n ^= n >> 13; return (n >> 8) / 16777215.0; }
        double L(double a, double b, double t) => a + (b - a) * t;
        return L(L(L(H(x, y, z), H(x + 1, y, z), u), L(H(x, y + 1, z), H(x + 1, y + 1, z), u), v), L(L(H(x, y, z + 1), H(x + 1, y, z + 1), u), L(H(x, y + 1, z + 1), H(x + 1, y + 1, z + 1), u), v), w);
    }
}
