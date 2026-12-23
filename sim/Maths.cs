using System.Text.Json.Serialization;
namespace ColdBlack.Sim;

/// <summary>64-bit vector. Godot axis convention: +X right, +Y up, -Z forward.</summary>
public struct D3 : IEquatable<D3>
{
    public double X, Y, Z;
    public D3(double x, double y, double z) { X = x; Y = y; Z = z; }
    public static readonly D3 Zero = new(0, 0, 0), Up = new(0, 1, 0), Right = new(1, 0, 0), Forward = new(0, 0, -1);
    public static D3 operator +(D3 a, D3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static D3 operator -(D3 a, D3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static D3 operator -(D3 a) => new(-a.X, -a.Y, -a.Z);
    public static D3 operator *(D3 a, double s) => new(a.X * s, a.Y * s, a.Z * s);
    public static D3 operator *(double s, D3 a) => a * s;
    public static D3 operator /(D3 a, double s) => a * (1 / s);
    public double Dot(D3 b) => X * b.X + Y * b.Y + Z * b.Z;
    public D3 Cross(D3 b) => new(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X);
    [JsonIgnore] public double LengthSq => Dot(this);
    [JsonIgnore] public double Length => Math.Sqrt(LengthSq);
    public D3 Norm() { var l = Length; return l < 1e-12 ? Zero : this / l; }
    public D3 ClampLen(double m) { var l = Length; return l > m && l > 0 ? this * (m / l) : this; }
    public double this[int i] => i == 0 ? X : i == 1 ? Y : Z;
    public D3 With(int i, double v) => i == 0 ? new(v, Y, Z) : i == 1 ? new(X, v, Z) : new(X, Y, v);
    public static D3 Lerp(D3 a, D3 b, double t) => a + (b - a) * t;
    /// <summary>Any unit vector perpendicular to this one.</summary>
    public D3 Perp() => (Math.Abs(Y) < 0.9 ? Cross(Up) : Cross(Right)).Norm();
    [JsonIgnore] public bool Finite => double.IsFinite(X) && double.IsFinite(Y) && double.IsFinite(Z);
    public bool Equals(D3 o) => X == o.X && Y == o.Y && Z == o.Z;
    public override bool Equals(object? o) => o is D3 d && Equals(d);
    public override int GetHashCode() => HashCode.Combine(X, Y, Z);
    public override string ToString() => $"({X:0.###}, {Y:0.###}, {Z:0.###})";
}

public struct Quat
{
    public double X, Y, Z, W;
    public Quat(double x, double y, double z, double w) { X = x; Y = y; Z = z; W = w; }
    public static readonly Quat Identity = new(0, 0, 0, 1);
    public static Quat Axis(D3 axis, double angle)
    {
        var s = DMath.Sin(angle / 2); return new(axis.X * s, axis.Y * s, axis.Z * s, DMath.Cos(angle / 2));
    }
    public static Quat operator *(Quat a, Quat b) => new(
        a.W * b.X + a.X * b.W + a.Y * b.Z - a.Z * b.Y,
        a.W * b.Y - a.X * b.Z + a.Y * b.W + a.Z * b.X,
        a.W * b.Z + a.X * b.Y - a.Y * b.X + a.Z * b.W,
        a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z);
    public static D3 operator *(Quat q, D3 v)
    {
        var u = new D3(q.X, q.Y, q.Z); var t = u.Cross(v) * 2; return v + t * q.W + u.Cross(t);
    }
    public Quat Inv() => new(-X, -Y, -Z, W);
    public Quat Norm()
    {
        var l = Math.Sqrt(X * X + Y * Y + Z * Z + W * W); return l < 1e-12 ? Identity : new(X / l, Y / l, Z / l, W / l);
    }
    /// <summary>Shortest rotation taking unit vector a to unit vector b.</summary>
    public static Quat FromTo(D3 a, D3 b)
    {
        var d = a.Dot(b); if (d < -0.999999) return Axis(a.Perp(), Math.PI);
        var c = a.Cross(b); return new Quat(c.X, c.Y, c.Z, 1 + d).Norm();
    }
    /// <summary>Orientation whose -Z points along f, with +Y as near to up as possible.</summary>
    public static Quat Look(D3 f, D3 up)
    {
        f = f.Norm(); var q = FromTo(D3.Forward, f); var u = q * D3.Up;
        var want = up - f * up.Dot(f); if (want.Length < 1e-6) return q; want = want.Norm();
        return (Axis(f, DMath.Atan2(u.Cross(want).Dot(f), u.Dot(want))) * q).Norm();
    }
    /// <summary>Rotation as axis * angle, angle in (-pi, pi].</summary>
    public D3 ToVec()
    {
        var q = W < 0 ? new Quat(-X, -Y, -Z, -W) : this; var v = new D3(q.X, q.Y, q.Z); var l = v.Length;
        return l < 1e-9 ? v * 2 : v * (2 * DMath.Atan2(l, q.W) / l);
    }
    public static Quat FromVec(D3 v) { var l = v.Length; return l < 1e-12 ? Identity : Axis(v / l, l); }
    public static Quat Slerp(Quat a, Quat b, double t) => (a * FromVec((a.Inv() * b).ToVec() * t)).Norm();
}

/// <summary>Axis-aligned box.</summary>
public struct Box
{
    public D3 Min, Max;
    public Box(D3 min, D3 max) { Min = min; Max = max; }
    public static Box Of(double x0, double x1, double y0, double y1, double z0, double z1) => new(new(x0, y0, z0), new(x1, y1, z1));
    public static Box At(D3 c, double sx, double sy, double sz) => new(c - new D3(sx, sy, sz) / 2, c + new D3(sx, sy, sz) / 2);
    [JsonIgnore] public D3 Center => (Min + Max) / 2;
    [JsonIgnore] public D3 Size => Max - Min;
    [JsonIgnore] public double Volume => Size.X * Size.Y * Size.Z;
    public Box Shift(D3 d) => new(Min + d, Max + d);
    public Box Grow(double g) => new(Min - new D3(g, g, g), Max + new D3(g, g, g));
    public bool Has(D3 p) => p.X >= Min.X && p.X <= Max.X && p.Y >= Min.Y && p.Y <= Max.Y && p.Z >= Min.Z && p.Z <= Max.Z;
    public bool Hits(in Box b) => Min.X < b.Max.X && Max.X > b.Min.X && Min.Y < b.Max.Y && Max.Y > b.Min.Y && Min.Z < b.Max.Z && Max.Z > b.Min.Z;
    public D3 Closest(D3 p) => new(Math.Clamp(p.X, Min.X, Max.X), Math.Clamp(p.Y, Min.Y, Max.Y), Math.Clamp(p.Z, Min.Z, Max.Z));
    /// <summary>Distance along the ray to the box, or +inf.</summary>
    public double Ray(D3 o, D3 d)
    {
        double t0 = 0, t1 = double.PositiveInfinity;
        for (int i = 0; i < 3; i++)
        {
            if (Math.Abs(d[i]) < 1e-12) { if (o[i] < Min[i] || o[i] > Max[i]) return double.PositiveInfinity; continue; }
            double a = (Min[i] - o[i]) / d[i], b = (Max[i] - o[i]) / d[i]; if (a > b) (a, b) = (b, a);
            t0 = Math.Max(t0, a); t1 = Math.Min(t1, b); if (t0 > t1) return double.PositiveInfinity;
        }
        return t0;
    }
    /// <summary>This box with another cut out of it: zero to six boxes.</summary>
    public IEnumerable<Box> Minus(Box c)
    {
        if (!Hits(c)) { yield return this; yield break; }
        var lo = Min; var hi = Max;
        for (int i = 0; i < 3; i++)
        {
            if (c.Min[i] > lo[i]) { yield return new Box(lo, hi.With(i, c.Min[i])); lo = lo.With(i, c.Min[i]); }
            if (c.Max[i] < hi[i]) { yield return new Box(lo.With(i, c.Max[i]), hi); hi = hi.With(i, c.Max[i]); }
        }
    }
}

/// <summary>Integer-only deterministic generator (splitmix64), identical on every machine.</summary>
public struct Rng
{
    public ulong S;
    public Rng(ulong seed) { S = seed; }
    public static ulong Hash(ulong a, ulong b = 0, ulong c = 0)
    {
        static ulong M(ulong z) { z += 0x9E3779B97F4A7C15; z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9; z = (z ^ (z >> 27)) * 0x94D049BB133111EB; return z ^ (z >> 31); }
        return M(M(M(a) ^ b) ^ c);
    }
    public static ulong Hash(ulong a, string s) { ulong h = 1469598103934665603; foreach (var ch in s) h = (h ^ ch) * 1099511628211; return Hash(a, h); }
    public ulong Next() { S += 0x9E3779B97F4A7C15; var z = S; z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9; z = (z ^ (z >> 27)) * 0x94D049BB133111EB; return z ^ (z >> 31); }
    /// <summary>Integer in [lo, hi].</summary>
    public long Int(long lo, long hi) => lo + (long)(Next() % (ulong)(hi - lo + 1));
    public bool Chance(int percent) => Int(0, 99) < percent;
    public T Pick<T>(IReadOnlyList<T> l) => l[(int)Int(0, l.Count - 1)];
    public double Unit() => (Next() >> 11) * (1.0 / (1UL << 53));
    public double Range(double a, double b) => a + (b - a) * Unit();
}
