using Godot;
namespace ColdBlack.Client;

public partial class Sfx
{
    /// <summary>A city heard from its streets, synthesised: a low bed of traffic all round, with now and then an electric car going by close, tyres hissing and its motor's whine falling as it passes.</summary>
    void MakeCity()
    {
        const double Len = 26; var r = new Random(91); var bed = Low(140); var bed2 = Low(60); var mid = Low(900); var mid2 = Low(260); var tyre = Low(1800); var tyre2 = Low(420);
        var cars = Enumerable.Range(0, 9).Select(k => (t0: 1.5 + k * Len / 9 + r.NextDouble() * 1.6, w: 1.1 + r.NextDouble() * 1.4, f: 380 + r.NextDouble() * 520, a: 0.25 + r.NextDouble() * 0.5, v: 0.6 + r.NextDouble() * 0.7)).ToArray();
        _w["city"] = Make(Len, (t, i) =>
        {
            double b = bed(N()) * 1.6 - bed2(N()) * 0.9, m = mid(N()) - mid2(N()), swell = 0.8 + 0.2 * Math.Sin(2 * Math.PI * t / 13) * Math.Sin(2 * Math.PI * t / 5.3);
            double near = 0, hiss = tyre(N()) - tyre2(N());
            foreach (var c in cars) { double x = (t - c.t0) / c.w; if (Math.Abs(x) > 3) continue; double env = Math.Exp(-x * x) * c.a; near += env * (hiss * 0.9 + Math.Sin(2 * Math.PI * c.f * (t - 0.04 * c.w / 1.5 * Math.Log(Math.Cosh(1.5 * x)))) * 0.05 * c.v); }
            return (b * 0.9 + m * 0.35) * swell + near;
        }, true);
    }
}
