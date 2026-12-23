using Godot;
namespace ColdBlack.Client;

/// <summary>Ship weapons as they come through the frame to somebody aboard: there is no air outside to carry them. All synthesised here; nothing recorded.</summary>
public partial class Sfx
{
    void MakeArms()
    {
        var a = Low(140); var b = Low(900); var c = Low(300); var d = Low(2200); var e = Low(180); var f = Low(500); var g = Low(90);
        // the cannon's breech through its mounting: a hard low knock and the feed's rattle after it
        _w["cannon"] = Make(0.22, (t, i) => a(N()) * Ex(t, 28) * 3.2 + Sin(58, t) * Ex(t, 22) * 0.6 + (t > 0.05 ? b(N()) * Ex(t - 0.05, 60) * 0.35 : 0) + Sin(410, t) * Ex(t, 70) * 0.12);
        // a laser pulse: the capacitor bank letting go, a falling electric snap and the coils ringing
        _w["laser"] = Make(0.3, (t, i) => Math.Sin(2 * Math.PI * (920 * t - 1100 * t * t)) * Ex(t, 14) * 0.22 + d(N()) * Ex(t, 120) * 0.4 + Sin(100, t) * Ex(t, 9) * 0.18 + Sin(200, t) * Ex(t, 12) * 0.08);
        // a rocket leaving its pod: the latch, then the motor's roar through the rails, quickly gone
        _w["rocket"] = Make(0.8, (t, i) => N() * Ex(t, 120) * 0.5 + c(N()) * Math.Min(1, t * 30) * Ex(t, 4.5) * 1.8 + e(N()) * Ex(t, 6) * 1.2);
        // the plating struck: a heavy clang with the hull ringing under it
        _w["hullhit"] = Make(1.0, (t, i) => f(N()) * Ex(t, 30) * 2 + (Sin(173, t) * 0.5 + Sin(419, t) * 0.3 + Sin(761, t) * 0.18 + Sin(1210, t) * 0.08) * Ex(t, 5.5) * 0.7 + g(N()) * Ex(t, 9) * 2.4);
        // the shield taking a hit: the generator's hum jumping and a dry crackle
        _w["shieldhit"] = Make(0.5, (t, i) => (Sin(120, t) + Sin(240, t) * 0.5) * Ex(t, 7) * 0.25 + (N() > 0.86 ? N() : 0) * Ex(t, 11) * 0.5);
    }
}
