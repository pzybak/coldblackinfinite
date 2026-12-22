using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>How a system's star lights everything in it: the colour of its light from its temperature, how strong it is where the eye is (its luminosity over the distance squared, squeezed the way an eye adapts), how thin the ambient is, how soft the shadows are and how big and bright its disc and glare.
/// Red dwarfs give a dim, deep orange light with thin ambient; stars like the sun the warm white home has always had; F, A and B stars a whiter, bluer, harder light; giants a big soft disc. The home system keeps the look it has always had, whatever its star (<see cref="Home"/>).</summary>
public sealed class StarLight
{
    // ---- tuning
    /// <summary>Sunlight on a surface square to it, for a sun-like star at its habitable distance.</summary>
    public const float Level = 2.6f;
    /// <summary>How much further from the sun's colour a star's light is pushed than its blackbody colour alone, cooler stars and hotter ones, so a red dwarf's light reads deep orange and a B star's blue the moment one arrives.</summary>
    const double Warm = 1.7, Cool = 1.4;
    /// <summary>Within this many doublings of the flux a world of the habitable zone gets, either way, the eye takes it all in its stride; past that the change shows, squeezed by <see cref="Far"/>.</summary>
    const double Easy = 1.5, Far = 0.2;
    /// <summary>The space ambient home has: colour and strength.</summary>
    static readonly Color Amb = new("8fa3b0"); const float AmbE = 0.05f;
    /// <summary>The shadow softness (the sun's angular size in degrees) home has, and the true angular size of a sun at one AU it stands for.</summary>
    const float Soft = 0.4f; const double SunAt1 = 6.957e8 / StarSystem.AU;

    /// <summary>The home system: drawn as it always has been, with the light of the old banded colours (<see cref="SpaceView.StarCol"/>) at one strength everywhere.</summary>
    public readonly bool Home;
    /// <summary>The colour of the light, its luminosity in suns, its radius in metres, how much of it the eye sees for its heat (<see cref="Seen"/>).</summary>
    public readonly Color Col; public readonly double Lum, R, Eye;
    public StarLight(StarSystem s)
    {
        Home = s.Id == StarSystem.Home; var k = s.Sun ?? StarKind.Sun; var b = s.Bodies[0]; Lum = k.Lum; R = b.R; Eye = Seen(b.TempK);
        Col = Home ? SpaceView.StarCol(b.TempK) : Of(b.TempK);
    }

    /// <summary>The colour of a star's light at a temperature: the colour of a glowing body (<see cref="StarKind.Blackbody"/>), set so a sun-like star gives the warm white home has always had (fff2e0). Red dwarfs come out deep orange, A and B stars blue-white.</summary>
    public static Color Of(double t)
    {
        static Vector3 B(double t) { uint c = StarKind.Blackbody(t); return new(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f); }
        var g = new Color("fff2e0"); var r = B(t) / B(5772); double x = t < 5772 ? Warm : Cool; r = new((float)Math.Pow(r.X, x), (float)Math.Pow(r.Y, x), (float)Math.Pow(r.Z, x)); var v = new Vector3(g.R * r.X, g.G * r.Y, g.B * r.Z); v /= Mathf.Max(v.X, Mathf.Max(v.Y, v.Z)); return new(v.X, v.Y, v.Z);
    }
    /// <summary>How bright a star's light looks for the same heat it gives, against a sun-like star: a red star's light is mostly red and infrared, which eyes see little of; a hot star's is whiter and harsher.</summary>
    public static double Seen(double t) => t < 5772 ? Math.Pow(Math.Max(t, 2000) / 5772, 1.1) : 1 + 0.35 * (1 - 5772 / t);

    /// <summary>The strength of the light (as a multiple of <see cref="Level"/>) at this many metres from the star: its flux against what a habitable world gets, squeezed by adapting eyes, times how much of it the eye sees. One everywhere at home.</summary>
    public float At(double m)
    {
        if (Home) return 1; double au = Math.Max(m, R * 1.5) / StarSystem.AU, f = Math.Log2(Math.Max(Lum, 1e-6) / (au * au)), e = Math.Sign(f) * Math.Max(Math.Abs(f) - Easy, 0);
        return (float)Math.Clamp(Eye * Math.Pow(2, Far * e), 0.3, 2.2);
    }
    /// <summary>The light's colour times its strength, for shaders that take one colour.</summary>
    public Color Lit(double m) => Col * At(m);
    /// <summary>How soft shadows are at this distance: the star's angular size, in degrees, against home's (0.4 for a sun at one AU). A red dwarf close in or a giant gives soft shadows, a small hot star far off sharp ones.</summary>
    public float Angle(double m) => Home ? Soft : (float)Math.Clamp(Soft * R / Math.Max(m, R * 1.5) / SunAt1, 0.08, 1);
    /// <summary>The ambient light in space: home's blue-grey, tinted by the star, thin under a red dwarf and a little thinner under a hard white star.</summary>
    public (Color c, float e) Ambient()
    {
        if (Home) return (Amb, AmbE); var g = new Color("fff2e0"); var c = new Color(Amb.R * Col.R / g.R, Amb.G * Col.G / g.G, Amb.B * Col.B / g.B); c = Amb.Lerp(c, 0.5f);
        return (c, AmbE * (float)(Eye < 1 ? 0.45 + 0.55 * Eye : 1.08 - 0.25 * (Eye - 1)));
    }
    /// <summary>How hard to drive the star's disc (unshaded, so this is its brightness against the picture's white), how wide its glare, as an angle in radians, from where the eye is, and how bright the glare (home's sun has 1). A red dwarf's glare is faint, a hot star's wide and hard; a giant's disc is big and soft, its glare little past its edge.</summary>
    public static (float disc, float glare, float halo) Disc(StarKind k, double R, double m)
    {
        double au = Math.Max(m, R * 1.5) / StarSystem.AU, flux = Math.Max(k.Lum, 1e-6) / (au * au);
        double eye = Seen(k.TempK); float disc = k.Giant ? 3f : (float)(6 * Math.Pow(eye, 1.5)); double glare = 0.0256 * Math.Clamp(Math.Pow(flux, 0.15), 0.3, 2.2) * Math.Pow(eye, 1.5), size = R / Math.Max(m, R * 1.5);
        return (disc, (float)Math.Max(glare, size * (k.Giant ? 3.2 : 5.5)), k.Giant ? 2 : (float)Math.Pow(eye, eye < 1 ? 3 : 4));
    }
}
