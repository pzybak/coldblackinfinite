using Godot;
using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Main
{
    /// <summary>The Anchor's rumble in the hull: faint where a jump drops a ship, filling the cabin as it closes on the disc. Silent everywhere else.</summary>
    void HoleSound(Ship? s, float amb)
    {
        float v = 0; if (s != null && W!.Sys.Hole && W.BodyNow.Length > 0) { double r = (s.Pos - W.BodyNow[0]).Length / W.Sys.Bodies[0].R; v = (float)Math.Clamp(Math.Log(Hole.Arrive * 3 / r) / Math.Log(Hole.Arrive), 0, 1); v = (0.12f + 0.88f * v * v) * Math.Min(1, amb + 0.4f); }
        Snd.Loop("abyss", v);
    }
}
