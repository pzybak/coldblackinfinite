using Godot;
namespace ColdBlack.Client;

public partial class Sfx
{
    /// <summary>The Anchor heard through the hull, synthesised: a deep rumble of filtered noise under two low tones a beat apart (31 and 33.5 Hz), swelling slowly, the frame of the ship humming to the radiation and the strain. It loops with the crossfade every synthesised loop gets.</summary>
    void MakeAbyss()
    {
        const double Len = 12; var lo = Low(55); var lo2 = Low(22); var mid = Low(160);
        _w["abyss"] = Make(Len, (t, i) =>
        {
            double w = 2 * Math.PI * t / Len, swell = 0.75 + 0.25 * Math.Sin(w) * Math.Sin(3 * w + 1);
            double tone = Math.Sin(2 * Math.PI * 31 * t) * 0.5 + Math.Sin(2 * Math.PI * 33.5 * t) * 0.5 + Math.Sin(2 * Math.PI * 62 * t + Math.Sin(w * 2)) * 0.08;
            return (lo(N()) * 8 - lo2(N()) * 3 + mid(N()) * 0.6) * swell + tone * 0.35 * (0.8 + 0.2 * Math.Sin(2 * w));
        }, true);
    }
}
