namespace ColdBlack.Sim;

public static partial class Hole
{
    /// <summary>The point of no return (rs): the last stable orbit. Inside it a ship falling in has no orbit to hold and no drive pushes back against a pull of a million m/s², so she is lost there and then, and the crew see the rest of the fall (client/src/Fall.cs).
    /// Supercruise, which drops out at this floor anywhere else, is caught by it here.</summary>
    public const double NoReturn = DiscIn;
    /// <summary>The least angular momentum (per kilogram) any circular orbit round the hole has, at the last stable orbit: √(GM r³)/(r − rs) at 3 rs. With less, nothing holds a ship up.</summary>
    public static readonly double LeastSpin = Math.Sqrt(27 * Mu * Rs) / 2;
    /// <summary>Whether a ship at rel from the hole (m), moving at vel against it, is past the point of no return: inside <see cref="NoReturn"/>, coming in, and turning about the hole too slowly to orbit it.</summary>
    public static bool Past(D3 rel, D3 vel) { double r = rel.Length; return r < NoReturn * Rs && rel.Dot(vel) < 0 && rel.Cross(vel).Length < LeastSpin; }
}

public partial class World
{
    /// <summary>A ship lost to the Anchor: past its point of no return, or through the horizon itself. She is gone with no wreck, and everybody aboard her with her, in a suit or not, inside the hull or out on it: nobody is rescued from beyond the horizon.
    /// She is insured as any other loss is (not to the law, so the policy pays). Lost here and not at the horizon because nothing can change what happens after; the client shows the rest.</summary>
    public void Fell(Ship s)
    {
        if (s.Destroyed || s.Safe || Mirror) return; var aboard = People.Where(p => p.Frame == s.Id && !p.Dead).ToList(); var cause = $"fell through the event horizon of the {Sys.Bodies[0].Name}";
        Destroy(s, cause, true); foreach (var p in aboard) { p.Adrift = -1; Kill(p, "your ship " + cause); }
    }
}
