using ColdBlack.Sim;

/// <summary>Bit patterns of the maths functions over many fixed inputs, to compare machines: .NET's <see cref="Math"/> (the platform's C library) beside <see cref="DMath"/> (the same everywhere).
/// `dotnet run -c Release --project tests -- --mathbits` prints a hash of each function's results; run it on two machines and compare. The Math column may differ between them, the DMath column must not.
/// It also prints how far DMath strays from Math, in units in the last place.</summary>
static class MathBits
{
    /// <summary>Inputs from a fixed xorshift, so every machine tries the same numbers. Each function gets its own mix of ranges: small, large, huge and tiny.</summary>
    static IEnumerable<double> Inputs(int seed, int n, params (double lo, double hi)[] ranges)
    {
        ulong s = 0x9E3779B97F4A7C15UL * (ulong)(seed + 1); for (int i = 0; i < n; i++) { s ^= s << 13; s ^= s >> 7; s ^= s << 17; var (lo, hi) = ranges[i % ranges.Length]; yield return lo + (hi - lo) * ((s >> 11) * (1.0 / 9007199254740992.0)); }
    }
    static IEnumerable<double> Mags(int seed, int n, bool neg) { ulong s = 0xD1B54A32D192ED03UL * (ulong)(seed + 1); for (int i = 0; i < n; i++) { s ^= s << 13; s ^= s >> 7; s ^= s << 17; double m = (1 + (s >> 11) * (1.0 / 9007199254740992.0)) * Math.Pow(2, (int)(s % 2000) - 1000); yield return neg && (s & 1 << 20) != 0 ? -m : m; } }
    /// <summary>Each function with its inputs: one argument, or two for atan2 and pow.</summary>
    public static IEnumerable<(string name, Func<double, double, double> sys, Func<double, double, double> port, (double, double)[] args)> Cases(int n)
    {
        (double, double)[] One(IEnumerable<double> xs) => xs.Select(x => (x, 0.0)).ToArray();
        var trig = One(Inputs(1, n, (-4, 4), (-100, 100), (-1e5, 1e5), (-1e9, 1e9), (-1e-6, 1e-6)).Concat(Mags(2, n / 8, true)));
        yield return ("sin", (x, _) => Math.Sin(x), (x, _) => DMath.Sin(x), trig);
        yield return ("cos", (x, _) => Math.Cos(x), (x, _) => DMath.Cos(x), trig);
        yield return ("tan", (x, _) => Math.Tan(x), (x, _) => DMath.Tan(x), trig);
        var unit = One(Inputs(3, n, (-1, 1), (-0.01, 0.01), (0.97, 1), (-1, -0.97)));
        yield return ("asin", (x, _) => Math.Asin(x), (x, _) => DMath.Asin(x), unit);
        yield return ("acos", (x, _) => Math.Acos(x), (x, _) => DMath.Acos(x), unit);
        yield return ("atan", (x, _) => Math.Atan(x), (x, _) => DMath.Atan(x), One(Inputs(4, n, (-3, 3), (-1e4, 1e4)).Concat(Mags(5, n / 8, true))));
        var pairs = Inputs(6, n, (-10, 10), (-1e6, 1e6)).Zip(Inputs(7, n, (-10, 10), (-1e-3, 1e-3), (-1e6, 1e6))).ToArray();
        yield return ("atan2", Math.Atan2, DMath.Atan2, pairs);
        yield return ("exp", (x, _) => Math.Exp(x), (x, _) => DMath.Exp(x), One(Inputs(8, n, (-2, 2), (-50, 50), (-745, 709), (-1e-9, 1e-9))));
        var pos = One(Inputs(9, n, (0, 2), (0.5, 1.5), (0, 1e6)).Concat(Mags(10, n / 4, false)));
        yield return ("log", (x, _) => Math.Log(x), (x, _) => DMath.Log(x), pos);
        yield return ("log10", (x, _) => Math.Log10(x), (x, _) => DMath.Log10(x), pos);
        yield return ("pow", Math.Pow, DMath.Pow, Inputs(11, n, (0, 4), (0, 1000), (0.9, 1.1)).Zip(Inputs(12, n, (-4, 4), (-30, 30), (-0.5, 3.5))).Concat(Inputs(13, n / 4, (-20, 20)).Zip(Inputs(14, n / 4, (-6, 6)).Select(v => Math.Round(v)))).ToArray());
        yield return ("cbrt", (x, _) => Math.Cbrt(x), (x, _) => DMath.Cbrt(x), One(Inputs(15, n, (-10, 10), (-1e9, 1e9)).Concat(Mags(16, n / 4, true))));
        yield return ("tanh", (x, _) => Math.Tanh(x), (x, _) => DMath.Tanh(x), One(Inputs(17, n, (-1, 1), (-25, 25), (-0.3, 0.3))));
    }
    static ulong Fnv(ulong h, double v) => (h ^ (ulong)BitConverter.DoubleToInt64Bits(v)) * 1099511628211UL;
    /// <summary>One hash of every DMath result over every case: the same on every machine, or the port is not portable.</summary>
    public static ulong PortHash(int n = 20000) { ulong h = 1469598103934665603UL; foreach (var c in Cases(n)) foreach (var (x, y) in c.args) h = Fnv(h, c.port(x, y)); return h; }
    public static int Run()
    {
        Console.WriteLine($"  {System.Runtime.InteropServices.RuntimeInformation.OSDescription}, {System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture}, .NET {Environment.Version}");
        Console.WriteLine("  function    Math (platform)   DMath (portable)  inputs  differ  worst ulps");
        foreach (var c in Cases(200000))
        {
            ulong hs = 1469598103934665603UL, hp = hs; int diff = 0; long worst = 0;
            foreach (var (x, y) in c.args)
            {
                double a = c.sys(x, y), b = c.port(x, y); hs = Fnv(hs, a); hp = Fnv(hp, b);
                if (BitConverter.DoubleToInt64Bits(a) != BitConverter.DoubleToInt64Bits(b) && !(double.IsNaN(a) && double.IsNaN(b))) { diff++; if (double.IsFinite(a) && double.IsFinite(b) && Math.Sign(a) == Math.Sign(b)) worst = Math.Max(worst, Math.Abs(BitConverter.DoubleToInt64Bits(a) - BitConverter.DoubleToInt64Bits(b))); else if (Math.Abs(a - b) > 1e-300) worst = long.MaxValue; }
            }
            Console.WriteLine($"  {c.name,-10}  {hs:x16}  {hp:x16}  {c.args.Length,6}  {diff,6}  {(worst == long.MaxValue ? "SIGN/INF" : worst.ToString())}");
        }
        Console.WriteLine($"  all DMath:  {PortHash():x16}");
        return 0;
    }
}
