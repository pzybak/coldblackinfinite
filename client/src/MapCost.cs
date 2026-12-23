using Godot;
namespace ColdBlack.Client;

/// <summary>What the two maps cost on the main thread, for the map bench (`tools/shots.sh OUT bench-`): time spent in their input, process and drawing this frame, and which view state was last drawn and on which frame, so the bench can tell how many frames an input took to reach the screen.</summary>
public static class MapCost
{
    /// <summary>Milliseconds spent in the maps' own code since the bench last cleared it.</summary>
    public static double Ms;
    /// <summary>The view last drawn (a hash of its centre, scale and selection) and the process frame it was drawn on.</summary>
    public static long Key; public static ulong Frame;
    public static long Start() => System.Diagnostics.Stopwatch.GetTimestamp();
    public static void Add(long t0) => Ms += System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
    /// <summary>Milliseconds by part (the chart's stars, route, landmarks; the side list's rebuild), since the bench last cleared them.</summary>
    public static readonly System.Collections.Generic.Dictionary<string, double> Parts = new();
    public static long Part(string name, long t0) { long t = Start(); Parts[name] = Parts.GetValueOrDefault(name) + System.Diagnostics.Stopwatch.GetElapsedTime(t0, t).TotalMilliseconds; return t; }
    public static void Drawn(long key) { Key = key; Frame = Engine.GetProcessFrames(); }
    public static long Of(double x, double z, double scale, string sel) => System.HashCode.Combine(x, z, scale, sel);
}
