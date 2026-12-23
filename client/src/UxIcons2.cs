using Godot;
namespace ColdBlack.Client;

/// <summary>More line icons from the mockups (Comms, Factions, Codex, the pop-ups), put into <see cref="Ux.Icons"/> the first time a page that draws them is built.</summary>
public static class UxIcons2
{
    static bool _in;
    public static void Add()
    {
        if (_in) return; _in = true;
        foreach (var (k, v) in new (string, string)[]
        {
            ("back", "<path d='M15 5l-7 7 7 7'/>"), ("fwd", "<path d='M9 5l7 7-7 7'/>"), ("home", "<path stroke-linejoin='round' d='M4 11l8-7 8 7v9h-5v-6H9v6H4z'/>"),
            ("mark", "<path stroke-linejoin='round' d='M6 3h12v18l-6-5-6 5z'/>"), ("marked", "<path fill='#fff' stroke-linejoin='round' d='M6 3h12v18l-6-5-6 5z'/>"),
            ("doc", "<path stroke-linejoin='round' d='M5 3h10l4 4v14H5zM15 3v4h4'/>"), ("x", "<path d='M6 6l12 12M18 6L6 18'/>"), ("recent", "<path d='M12 3a9 9 0 1 0 0 18a9 9 0 1 0 0-18M12 7v5l3 2'/>"),
            ("up", "<path d='M6 15l6-6 6 6'/>"), ("down", "<path d='M6 9l6 6 6-6'/>"), ("warn", "<path d='M12 3l9 16H3z'/><path d='M12 10v4M12 17v.5'/>"), ("ban", "<circle cx='12' cy='12' r='9'/><path d='M6 6l12 12'/>"),
            ("spark", "<path fill='#fff' stroke='none' d='M12 2Q12 12 22 12Q12 12 12 22Q12 12 2 12Q12 12 12 2z'/>"), ("shield", "<path stroke-linejoin='round' d='M12 3l8 3v6c0 5-3.5 8-8 9-4.5-1-8-4-8-9V6z'/>"),
            ("planet", "<circle cx='12' cy='12' r='6'/><path d='M6.5 14.5C3 16.7 1.5 18.5 2.3 19.5c1.2 1.5 6.7-1 12.2-5.3S23.4 5.5 22.2 4c-.8-1-3.2-.4-6.2 1.3'/>"),
            ("perk-ok", "<path stroke-linecap='round' d='M5 12l5 5 9-10'/>"), ("perk-no", "<path stroke-linecap='round' d='M6 6l12 12M18 6L6 18'/>"), ("perk-customs", "<path stroke-linecap='round' d='M4 12h16M12 4v16M7 7l10 10'/>"),
            ("perk-fuel", "<path stroke-linecap='round' stroke-linejoin='round' d='M7 21V5h7v16M14 9h3l2 3v6a2 2 0 0 1-4 0v-3h-1M4 21h13'/>"), ("perk-jobs", "<path stroke-linejoin='round' d='M4 8h16v12H4zM9 8V5h6v3'/>"),
        }) Ux.Icons[k] = v;
        _ = CodexBook.Pages; foreach (var a in CodexBook.Areas) Ux.Icons["area-" + a.id] = $"<path stroke-linecap='round' stroke-linejoin='round' d='{a.icon}'/>";
    }
}
