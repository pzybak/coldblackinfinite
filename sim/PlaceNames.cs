namespace ColdBlack.Sim;

/// <summary>Keeping place names unique. Outside the home system and its first neighbour (named by hand), every place is named after its star or its world, whose names are unique in the galaxy (<see cref="Galaxy.GivenName"/>), so a name only has to be kept unique within its own system: these give the first that no site here (nor anything else the caller counts) bears yet.</summary>
public partial class StarSystem
{
    /// <summary>Whether a site here other than the one with the given id has the name, or the caller's own test says it is taken.</summary>
    bool Borne(string name, string except, Func<string, bool>? taken) => Sites.Any(x => x.Name == name && x.Id != except) || taken?.Invoke(name) == true;
    /// <summary>The name, or with 2, 3, … after it until none here has it.</summary>
    public string Fresh(string name, string except = "", Func<string, bool>? taken = null) { if (!Borne(name, except, taken)) return name; for (int i = 2; ; i++) if (!Borne($"{name} {i}", except, taken)) return $"{name} {i}"; }
    /// <summary>"prefix-n" with n from 10 to 99, the first free one from the number rolled.</summary>
    public string Numbered(string prefix, long n, string except = "", Func<string, bool>? taken = null)
    {
        for (int k = 0; k < 90; k++) { var t = $"{prefix}-{10 + (n - 10 + k) % 90}"; if (!Borne(t, except, taken)) return t; }
        return Fresh($"{prefix}-{n}", except, taken);
    }
    /// <summary>A lost ship's name for a wreck here, "Derelict: Fair Copy, Caleisil" (or with another lead, such as "Old beacon"): the ship rolled (its place in <see cref="Naming.Lost"/>), else the next on the list that no wreck here carries.</summary>
    public string Wreck(string lead, int roll, string except = "", Func<string, bool>? taken = null)
    {
        var l = Naming.Lost; roll = Math.Max(0, roll); for (int k = 0; k < l.Length; k++) { var n = $"{lead}: {l[(roll + k) % l.Length]}, {Name}"; if (!Borne(n, except, taken)) return n; }
        return Fresh($"{lead}: {l[roll % l.Length]}, {Name}", except, taken);
    }
    /// <summary>Where a place on a world's ground is, as a grid reference: the face of the world's cube and the cell on it ("C412-87").</summary>
    public static string Grid(int face, long x, long y) => $"{(char)('A' + face)}{x}-{y}";
}
