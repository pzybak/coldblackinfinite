using Godot;
namespace ColdBlack.Client;

public partial class Sfx
{
    AudioStreamPlayer? _fall;
    /// <summary>The score of the fall into the Anchor (<see cref="Fall"/>), synthesised: the hole's rumble and its two low tones a beat apart swelling and climbing as the light blueshifts, the hull groaning under the tide at each creak,
    /// a cold high chord coming in past the horizon, everything rising as the last light is drawn into a thread, then silence, and one quiet tone into the dark. 26 seconds, in step with the pictures.</summary>
    void MakeFall()
    {
        const double Len = 26, Cut = Fall.Out, Ring = Fall.Out + 0.9; var lo = Low(48); var lo2 = Low(18); var mid = Low(220); var hiss = Low(3000); var hiss2 = Low(900); var gr = Low(380); var gr2 = Low(90); var ck = Low(2400);
        double ph1 = 0, ph2 = 0, ph3 = 0, gph = 0, dt = 1.0 / SR; double[] chord = { 1, 1.5, 2.0, 2.997, 4.01 }; var cph = new double[chord.Length];
        static double S(double a, double b, double t) { double x = Math.Clamp((t - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
        _w["fall"] = Make(Len, (t, i) =>
        {
            if (t >= Cut && t < Ring) return 0;   /* the light goes out: nothing */
            if (t >= Ring) { double u = t - Ring; return (Math.Sin(2 * Math.PI * 196 * u) * 0.85 + Math.Sin(2 * Math.PI * 392.4 * u) * 0.1 + Math.Sin(2 * Math.PI * 588 * u) * 0.04) * Math.Min(1, u / 0.6) * Math.Exp(-u * 0.55) * 0.22; }   /* one tone into the dark */
            double swell = 0.3 + 0.7 * S(0, Cut, t) * S(0, Cut, t), climb = 1 + 0.5 * S(4, Cut, t) + 1.2 * S(Fall.Tide, Cut, t), fade = Math.Min(1, (Cut - t) / 0.03);
            ph1 += 2 * Math.PI * 31 * climb * dt; ph2 += 2 * Math.PI * 33.5 * climb * dt; ph3 += 2 * Math.PI * 62 * climb * dt;
            double rumble = (lo(N()) * 9 - lo2(N()) * 3 + mid(N()) * 0.7 * S(6, Cut, t)) * swell + (Math.Sin(ph1) * 0.5 + Math.Sin(ph2) * 0.5 + Math.Sin(ph3) * 0.12) * 0.4 * swell;
            // the hull groaning at each creak: a low strained tone sliding down under grinding noise, and a crack on the hardest
            double groan = 0, gf = 0, crack = 0; foreach (var (ct, k) in Fall.Creaks) { double d = t - ct; if (d < 0 || d > 1.6) continue; double env = Math.Sin(Math.PI * Math.Min(1, d / 1.6)) * Math.Exp(-d * 1.2) * k; groan += env; gf = 74 - 22 * d + 9 * k; if (k >= 0.8 && d < 0.25) crack += ck(N()) * Math.Exp(-d * 30) * 3 * k; }
            if (gf > 0) gph += 2 * Math.PI * gf * dt; groan = groan * (Math.Sin(gph) + 0.45 * Math.Sin(2.01 * gph) + 0.2 * Math.Sin(3.03 * gph)) * (0.55 + 0.9 * Math.Abs(gr(N()) * 6)) + crack;
            groan = groan * 0.35 - gr2(groan) * 0.2;
            // past the horizon a cold chord comes in and climbs with the blueshift; the thread is a rising rush of noise
            double ch = 0, cf = 220 * (1 + 0.35 * S(Fall.Cross, Cut, t) + 1.6 * S(Fall.Tide, Cut, t)); for (int k = 0; k < chord.Length; k++) { cph[k] += 2 * Math.PI * cf * chord[k] * (1 + 0.002 * k) * dt; ch += Math.Sin(cph[k]) / (1 + k * 0.9); } ch *= 0.05 * S(Fall.Cross - 1, Fall.Cross + 4, t) * (1 + 1.5 * S(Fall.Tide, Cut, t)) * (0.8 + 0.2 * Math.Sin(2 * Math.PI * 0.7 * t));
            double rush = (hiss(N()) - hiss2(N())) * 0.9 * S(Fall.Tide - 1, Cut, t) * S(Fall.Tide - 1, Cut, t);
            return Math.Tanh((rumble * 0.55 + groan + ch + rush) * 1.1) * 0.8 * fade;   /* the climax leans into a soft limit, never a clip */
        });
        AddChild(_fall = new AudioStreamPlayer { Stream = _w["fall"], Bus = "Master", VolumeDb = -2 });
    }
    /// <summary>Starts the fall's score from its beginning, or stops it when the fall is cut short.</summary>
    public void FallScore(bool on) { if (_fall == null) return; if (on) _fall.Play(); else _fall.Stop(); }
}
