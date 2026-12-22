using Godot;
namespace ColdBlack.Client;

/// <summary>Shader parameter names made once and kept: a C# string passed as a Godot name makes a new one every call, and several are set every frame.</summary>
static class Sn
{
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, StringName> _d = new();
    public static StringName Of(string s) => _d.TryGetValue(s, out var n) ? n : _d.GetOrAdd(s, k => new StringName(k));
}
