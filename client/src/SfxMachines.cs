using Godot;
namespace ColdBlack.Client;

public partial class Sfx
{
    /// <summary>Machines synthesised: the jump drive spooling up and the ship between the stars, a cell charger's transformer, a maintenance drone's rotors.
    /// Each is built to about the loudness of the recorded loops (-18 dB RMS), so the levels set for them compare with the ship's machines. Tones are rounded to whole cycles of the loop so its crossfade does not dip.</summary>
    void MakeMachines()
    {
        static Func<double, double> Q(double sec) { double l = sec * 7 / 8; return f => Math.Round(f * l) / l; }   /* Make crossfades the last eighth into the start: the loop is 7/8 of what is made */
        { var q = Q(4); var n1 = Low(1200); var n2 = Low(250); double f0 = q(50), w = q(880);
            // the jump drive charging: a big rotating machine, its hum rich in harmonics and a turbine's whine over it; the pitch is raised as it spools (ShipSound)
            _w["spool"] = Make(4, (t, i) => Sin(f0, t) * 0.12 + Sin(f0 * 2, t) * 0.08 + Sin(f0 * 3, t) * 0.055 + Sin(f0 * 4, t) * 0.035 + Math.Sin(2 * Math.PI * w * t + 0.6 * Math.Sin(2 * Math.PI * q(3) * t)) * 0.03 + (n1(N()) - n2(N())) * 0.12, true); }
        { var q = Q(8); var r1 = Low(90); var r2 = Low(30); double a = q(41), b = q(61.5), c = q(41.6);
            // between the stars: a deep rumble through the frame, two low tones beating slowly against each other, swelling and easing
            _w["transit"] = Make(8, (t, i) => ((r1(N()) - r2(N()) * 0.5) * 1.5 + Sin(a, t) * 0.05 + Sin(c, t) * 0.04 + Sin(b, t) * 0.03) * (0.85 + 0.15 * Math.Sin(2 * Math.PI * q(0.5) * t)), true); }
        { var q = Q(2); double f = q(100); var hs = Low(3000); var hl = Low(1500);
            // a cell charger: its transformer's hum at twice the mains, a little buzz from the core's laminations
            _w["charger"] = Make(2, (t, i) => Sin(f, t) * 0.1 + Sin(f * 2, t) * 0.07 + Sin(f * 3, t) * 0.04 + Math.Tanh(3 * Sin(f, t)) * 0.03 + (hs(N()) - hl(N())) * 0.03, true); }
        { var q = Q(2); var b1 = Low(3200); var b2 = Low(450); double bp = q(115), m = q(230);
            // the maintenance drone: four small rotors, air chopped at their blade rate, and their motors' whine
            _w["drone"] = Make(2, (t, i) => (b1(N()) - b2(N())) * 0.55 * (0.6 + 0.4 * Sin(bp, t)) + Sin(m, t) * 0.04 + Sin(m * 2, t) * 0.03 + Sin(q(m * 2.03), t) * 0.02, true); }
    }
}
