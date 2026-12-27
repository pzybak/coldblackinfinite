using System.Text.RegularExpressions; using ColdBlack.Sim;

/// <summary>Where the repo's sources are, from any build folder: up from the test binary, then up from the working folder (CI runs from the repo root), or CBI_SOURCE.</summary>
static class Repo
{
    public static string? Dir()
    {
        if (Environment.GetEnvironmentVariable("CBI_SOURCE") is { Length: > 0 } e && File.Exists(Path.Combine(e, "sim", "World.cs"))) return e;
        foreach (var from in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() }) for (var d = new DirectoryInfo(from); d != null; d = d.Parent) if (File.Exists(Path.Combine(d.FullName, "sim", "World.cs"))) return d.FullName;
        return null;
    }
    /// <summary>A source file by its path from the repo root; throws with a clear message if the sources cannot be found.</summary>
    public static string Read(string rel) => File.ReadAllText(Path.Combine(Dir() ?? throw new Exception("the repo's sources are not above the test binary or the working folder; set CBI_SOURCE"), rel));
}

/// <summary>How much longer than on a desk machine a timing check may take. Shared CI runners are slower and noisier: the workflow sets CBI_SLOW (3 there); 1 by default.</summary>
static class Slow { public static readonly double K = double.TryParse(Environment.GetEnvironmentVariable("CBI_SLOW"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var k) && k >= 1 ? k : 1; }

/// <summary>The same world on every machine: the portable maths gives the same bits as recorded, nothing in the simulation calls the platform's maths, and the fingerprints of generation, a short run of bots and a save match those recorded.
/// CI runs these on Windows and Linux, so a platform difference shows at once. When a change is meant to alter the world, run `--fingerprint` and update <see cref="Expected"/> on purpose.</summary>
static class DeterminismTests
{
    /// <summary><see cref="MathBits.PortHash"/>: changes only if DMath itself is changed.</summary>
    const ulong PortHash = 0x280c4ebef18cbfa5UL;
    /// <summary>`--fingerprint 7`, recorded after the portable maths went in; re-recorded when contracts kept their crew split and saves the syndicate treasury, roles and ships' split in force (save version 4): built and woken change because station boards' contracts carry the new fields; world and bots re-recorded when players kept a credit record, loans their financed ship and missed payments, and a supervised run (save version 5); and again when players kept stored parts, ships a ferry and syndicates an emblem (save version 6), the bots' jumps and trips unchanged.; world and bots again when the drill and spare hull patches moved from the airlock locker to the hold All five re-recorded when names became unique in the galaxy (claimed stars' given names numbered, places named after their star or world): only names changed, the same places at 20,961 claims and the bots' trips the same.</summary>
    static readonly (string, string)[] Expected = { ("built", "2A82D0AB27A7F2CD"), ("charts", "E8EC42500C8D2EAB"), ("woken", "54112CF804AFA907"), ("world", "5D285A0BB3DF6502"), ("bots", "C88593083F1486B1  (5 systems, jumps 2, trips 10)") };
    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("portable maths: the same bits as recorded, near the platform's, sine and cosine as one", () =>
        {
            ulong h = MathBits.PortHash(); Is(h == PortHash, $"DMath gives {h:x16}, recorded {PortHash:x16}: the port is not the same on this machine, or DMath was changed");
            long worst = 0; foreach (var c in MathBits.Cases(4000)) foreach (var (x, y) in c.args) { double a = c.sys(x, y), b = c.port(x, y); if (double.IsNaN(a) || double.IsNaN(b)) { Is(double.IsNaN(a) == double.IsNaN(b), $"{c.name}({x}, {y}): {a} and {b}"); continue; } if (a == b) continue; Is(double.IsFinite(a) && Math.Sign(a) == Math.Sign(b), $"{c.name}({x}, {y}): {a} and {b}"); worst = Math.Max(worst, Math.Abs(BitConverter.DoubleToInt64Bits(a) - BitConverter.DoubleToInt64Bits(b))); }
            Is(worst <= 4, $"DMath strays {worst} ulps from Math");
            foreach (var x in new[] { 0.0, -0.0, 1e-300, 0.5, 2, -7, 1e6, 1e22, -3e300, double.PositiveInfinity, double.NaN }) { var (s, c) = DMath.SinCos(x); Is(BitConverter.DoubleToInt64Bits(s) == BitConverter.DoubleToInt64Bits(DMath.Sin(x)) && BitConverter.DoubleToInt64Bits(c) == BitConverter.DoubleToInt64Bits(DMath.Cos(x)), $"SinCos({x})"); }
            Is(DMath.Sin(1e22) == -0.8522008497671888 && DMath.Cos(1e22) == 0.523214785395139 && DMath.Sin(1e300) == -0.8178819121159085, "huge arguments are reduced exactly");
            Is(DMath.Pow(-2, 3) == -8 && DMath.Pow(2, 0.5) == Math.Sqrt(2) && double.IsNaN(DMath.Pow(-2, 0.5)) && DMath.Pow(0, -1) == double.PositiveInfinity && DMath.Exp(-800) == 0 && DMath.Log(0) == double.NegativeInfinity && DMath.Atan2(0, -1) == Math.PI, "special values");
        });
        T("portable maths: nothing in the simulation, network code or server calls the platform's maths", () =>
        {
            var root = Repo.Dir(); Is(root != null, "sources not found; set CBI_SOURCE"); var bad = new List<string>();
            foreach (var dir in new[] { "sim", "net", "server" }) foreach (var f in Directory.EnumerateFiles(Path.Combine(root!, dir), "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")))
            {
                var lines = File.ReadAllLines(f); for (int i = 0; i < lines.Length; i++) if (Regex.IsMatch(lines[i], @"(?<![\w.])(Math|MathF|double|float)\.(Sin|Cos|Tan|Asin|Acos|Atan2?|Exp|Log10|Log2?|Pow|Cbrt|Tanh|Sinh|Cosh|SinCos|Hypot|FusedMultiplyAdd)\(")) bad.Add($"{Path.GetRelativePath(root!, f)}:{i + 1}");
            }
            Is(bad.Count == 0, $"use DMath (tools/portable-maths.sh does it): {string.Join(", ", bad.Take(12))}{(bad.Count > 12 ? $" and {bad.Count - 12} more" : "")}");
        });
        T("fingerprints: generation, a day woken, a save and bots trading come out as recorded on every machine", () =>
        {
            var got = Career.Prints(7); var want = Expected.ToDictionary(x => x.Item1, x => x.Item2); var diff = got.Where(g => !want.TryGetValue(g.Item1, out var v) || v != g.Item2).ToList();
            Is(diff.Count == 0, $"changed: {string.Join("; ", diff.Select(d => $"{d.Item1} {d.Item2} (recorded {(want.TryGetValue(d.Item1, out var v) ? v : "nothing")})"))}");
        });
    }
}
