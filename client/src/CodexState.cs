using Godot;
namespace ColdBlack.Client;

/// <summary>One tab of the Codex: the page it shows ("home", a page id, or "?words" for a search) and where back and forward lead.</summary>
public class CodexTab { public List<string> Back = new(), Fwd = new(); public string Page = "home"; }

/// <summary>The Codex as the player left it: open tabs, the one in front, bookmarks and recently viewed pages. Kept in the user data folder (codex.json), never in a save, so it is the same in every game on this machine.</summary>
public class CodexState
{
    public List<CodexTab> Tabs = new() { new() }; public int On; public List<string> Marks = new(), Recent = new();
    /// <summary>Counts every change, so the page is drawn again.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public int Ver;
    /// <summary>Where it is kept; null keeps it only in memory (the screenshot tour).</summary>
    public static string? Path = "user://codex.json";
    static readonly System.Text.Json.JsonSerializerOptions Opt = new() { IncludeFields = true };
    public CodexTab Tab => Tabs[Math.Clamp(On, 0, Tabs.Count - 1)];
    public static CodexState Load()
    {
        try { if (Path != null && Godot.FileAccess.FileExists(Path)) { var s = System.Text.Json.JsonSerializer.Deserialize<CodexState>(Godot.FileAccess.GetFileAsString(Path), Opt); if (s is { Tabs.Count: > 0 }) { s.On = Math.Clamp(s.On, 0, s.Tabs.Count - 1); return s; } } } catch (Exception e) { GD.PushWarning($"codex.json: {e.Message}"); }
        return new();
    }
    public void Save() { Ver++; if (Path == null) return; try { using var f = Godot.FileAccess.Open(Path, Godot.FileAccess.ModeFlags.Write); f?.StoreString(System.Text.Json.JsonSerializer.Serialize(this, Opt)); } catch (Exception e) { GD.PushWarning($"codex.json: {e.Message}"); } }
}
