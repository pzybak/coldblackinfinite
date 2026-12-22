using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Main
{
    int _jWas; string _jShip = "";
    /// <summary>The jump drive heard from aboard: the jump itself, a slam through the frame and a long low roll; the ship rumbling between the stars; and dropping out at the other star with a jolt and the hull settling.
    /// The spool-up through the charge is in <see cref="ShipSound"/>, in the engine room. All of it is the ship's own structure, so it is heard in vacuum too, low and dull through the World bus's filter.</summary>
    void JumpSounds(Ship? s, bool live, float amb)
    {
        int now = s?.Jumping ?? 0; if (s != null && s.Id == _jShip && now != _jWas && (P.Seated || W!.RoomOf(P).ship == s))
        {
            if (now == 2) { Snd.Play("jump", 0.9f); _shake = Mathf.Max(_shake, P.Seated ? 0.35f : 0.6f); Pad.Jolt(0.5f, 0.8f, 0.6f); }
            else if (_jWas == 2) { Snd.Play("dropout", 0.75f); _shake = Mathf.Max(_shake, P.Seated ? 0.25f : 0.45f); Pad.Jolt(0.6f, 0.7f, 0.35f); }
        }
        _jWas = now; _jShip = s?.Id ?? "";
        float k = live && now == 2 ? Mathf.Clamp((float)(s!.JumpT / JumpDrive.Transit), 0, 1) : 0; Snd.Loop("transit", live && now == 2 ? 0.2f * amb * Mathf.Min(1, (float)s!.JumpT * 1.5f) : 0, 0.92f + 0.16f * k);
    }
}
