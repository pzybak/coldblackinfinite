namespace ColdBlack.Sim;

public partial class World
{
    /// <summary>A hull low over the ground of body i against the places there, the crashed ships and the outcrops' rocks, as against a station (<see cref="Contact"/>). n is the way down to the ship from the body's middle, in the body's axes. A ship standing on the ground is left alone.</summary>
    void PlaceHits(Ship s, int i, D3 n)
    {
        if (s.Landed) return;
        foreach (var pl in PlacesNear(i, n, PlaceReach + 60))
        {
            if (Spot(pl.Id) is not { } g) continue; var def = PlaceDef(pl); var (fp, fv, fr, _) = GroundPose(g, true); var inv = fr.Inv(); var lp = inv * (s.Pos - fp);
            if ((lp - def.Envelope.Center).Length > def.Envelope.Size.Length / 2 + 40) continue;
            Contact(s, def, lp, inv * s.Rot, inv * (s.Vel - fv), fr, pl.Name); if (s.Destroyed) return;
        }
    }
}
