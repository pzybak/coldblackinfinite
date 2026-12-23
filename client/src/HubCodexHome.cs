using Godot;
namespace ColdBlack.Client;

/// <summary>The Codex's home page (the six topic areas with their top entries, bookmarks and recently viewed) and its search results.</summary>
public partial class Ui
{
    void CodexHome(Container m)
    {
        var row = Ux.Row(m, 28); row.Alignment = BoxContainer.AlignmentMode.Begin; var main = Ux.Col(row, 16); main.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        CxTitle(main, "Codex");
        var grid = new GridContainer { Columns = 3 }; grid.AddThemeConstantOverride("h_separation", 12); grid.AddThemeConstantOverride("v_separation", 12); main.AddChild(grid);
        foreach (var a in CodexBook.Areas)
        {
            var box = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; box.AddThemeStyleboxOverride("panel", new CutBox { Fill = CxBox, Edge = Ux.Line, ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 14, ContentMarginBottom = 14 }); grid.AddChild(box);
            var v = Ux.Col(box, 8); var id = "area-" + a.id;
            var head = new Button { Flat = true, FocusMode = Ux.Focusing() ? FocusModeEnum.All : FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand, SizeFlagsHorizontal = SizeFlags.ShrinkBegin, CustomMinimumSize = new(0, 24) };
            foreach (var st in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" }) head.AddThemeStyleboxOverride(st, new StyleBoxEmpty()); var hr = Ux.Row(null, 10); hr.MouseFilter = MouseFilterEnum.Ignore; head.AddChild(hr); Ux.Glyph(hr, "area-" + a.id, 22, Ux.Amber, 1.8f); var hl = Ux.Caps(hr, a.name, 12, Ux.Strong, 0.12f);
            head.Pressed += () => Follow(id); head.MouseEntered += () => hl.AddThemeColorOverride("font_color", Ux.Light); head.MouseExited += () => hl.AddThemeColorOverride("font_color", Ux.Strong); hr.Resized += () => head.CustomMinimumSize = hr.Size; v.AddChild(head);
            var list = Ux.Col(v, 3); foreach (var e in a.top) if (CodexBook.Find(e) is { } p) CxPageLink(list, p.Id, 15, e);
        }
        var side = Ux.Col(row, 18); side.CustomMinimumSize = new(250, 0); side.AddChild(new Control { CustomMinimumSize = new(0, 34) });
        void List(string name, string icon, IEnumerable<string> ids)
        {
            var v = Ux.Col(side, 4); var h = Ux.Row(v, 8); Ux.Glyph(h, icon, 13, Ux.Muted, 2); Ux.Caps(h, name, 10, Ux.Muted, 0.16f); Ux.Rule(v);
            foreach (var id in ids.Where(x => CodexBook.Pages.ContainsKey(x))) CxPageLink(v, id, 15);
        }
        List("Bookmarks", "mark", Cx.Marks); List("Recently viewed", "recent", Cx.Recent);
    }

    /// <summary>What a search found: each page's name as a link with the first sentence of its text under it.</summary>
    void CodexResults(Container m, string q)
    {
        var main = Ux.Col(m, 14); CxTitle(main, q);
        var found = CodexBook.Search(q); if (found.Count == 0) { Ux.Text(main, "No page matches.", 17, Ux.Muted); return; }
        foreach (var p in found) { var v = Ux.Col(main, 0); CxPageLink(v, p.Id, 17); var g = p.Gist; if (g != "") Ux.Para(v, g, 15, Ux.Muted); }
    }
}
