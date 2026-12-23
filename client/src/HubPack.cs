using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The hub's Pack tab: how full the pack is, its squares and quick slots, what is in hand with Use and Drop; Condition (the body, part by part, and the suit); and what can be made by hand from what is carried now.</summary>
public partial class Ui
{
    static readonly (string id, string name)[] BodyParts = { ("head", "Head"), ("torso", "Torso"), ("arml", "Left arm"), ("armr", "Right arm"), ("legl", "Left leg"), ("legr", "Right leg") };
    public void Pack() => Show("pack", "Pack", 0, 0, () =>
    {
        PackKeys(); var (a, b) = HubSplit(676, 10, 14);
        var top = Ux.Row(a, 14); top.CustomMinimumSize = new(0, 30); Ux.Caps(top, "Carried"); Ux.Bar(top, () => M.W == null ? 0 : (float)(P.Bulk() / Player.BagMax)); Ux.IconText(top, "bulk", $"{P.Bulk():0.#} / {Player.BagMax:0}", 16, Ux.Sub, 16, 6);
        Ux.Btn(top, "Sort", Ux.Kind.Secondary, () => M.Send(new CSlot("pack", 0, "sort")), true, 10, new(12, 8));
        a.AddChild(new SlotView { U = this, Store = "pack" });
        if (P.InHand is { Length: > 0 } h)
        {   // what is in hand
            a.AddChild(new Control { CustomMinimumSize = new(0, 0) }); var it = Items.Get(h); var box = Ux.Item(a, false, null, Ux.Amber, new(16, 12)); ((CutBox)box.GetThemeStylebox("panel")).Fill = Ux.A(Ux.Amber, 0.07f); var r = Ux.Row(box, 16);
            var pic = new TextureRect { Texture = ItemArt.Icon(h), CustomMinimumSize = new(34, 34), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter, TextureFilter = TextureFilterEnum.LinearWithMipmaps }; r.AddChild(pic);
            var v = Ux.Col(r, 0); v.SizeFlagsHorizontal = SizeFlags.ExpandFill; var n = Ux.Row(v, 0); Ux.Text(n, it.Name, 18, Ux.Strong, 600); Ux.Text(n, " · in hand", 18, Ux.Muted);
            var chips = Ux.Row(v, 18); Ux.IconText(chips, "bulk", $"{it.Bulk:0.#}", 15, Ux.Muted, 13, 4, 400, 2.2f);
            Ux.Btn(r, "Use", Ux.Kind.Secondary, () => M.Send(new CItem("use", h)), it.Use != "", 10, new(14, 10)).SizeFlagsVertical = SizeFlags.ShrinkCenter;
            Ux.Btn(r, "Drop", Ux.Kind.Secondary, () => M.Send(new CSlot("pack", P.Slot, "ground")), true, 10, new(14, 10)).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }
        Ux.Caps(b, "Condition"); var cond = Ux.Row(b, 22);
        cond.AddChild(new TextureRect { Texture = Ux.Figure(k => World.Part(P, k)), CustomMinimumSize = new(100, 217), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, TextureFilter = TextureFilterEnum.LinearWithMipmaps });
        var parts = Ux.Col(cond, 10); parts.SizeFlagsHorizontal = SizeFlags.ExpandFill; parts.SizeFlagsVertical = SizeFlags.ShrinkCenter; bool any = false;
        foreach (var (k, name) in BodyParts) { double hp = World.Part(P, k); if (hp > 99) continue; any = true; Ux.Pair(parts, name, $"{hp:0}%", Ux.PartText(hp)); }
        if (!any) Ux.Text(parts, "Unhurt", 17, Ux.Good); Ux.Rule(parts); Ux.IconText(parts, "suit", P.SuitOn ? $"Suit on, {P.SuitO2:0}% oxygen" : "Suit off", 17, P.SuitOn ? Ux.Body : Ux.Muted, 18, 8, 400, 1.8f);
        var make = Items.Recipes.Where(r => r.Machine == "hand" && r.In.All(i => P.Has(i.id, i.n))).ToList(); if (make.Count == 0) return;
        b.AddChild(new Control { CustomMinimumSize = new(0, 6) }); Ux.Caps(b, "Make by hand");
        foreach (var rc in make)
        {
            var box = Ux.Item(b, false, null, null, new(12, 10)); var r = Ux.Row(box, 12); Ux.Text(r, string.Join(" + ", rc.In.Select((x, i) => $"{(i == 0 ? Name(x.id) : Name(x.id).ToLowerInvariant())} ×{x.n}")), 14, Ux.Muted);
            Ux.Glyph(r, "arrow", 16, Ux.Faint); Ux.Text(r, $"{Name(rc.Out)} ×{rc.Count}", 17, Ux.Strong, 600).SizeFlagsHorizontal = SizeFlags.ExpandFill; Ux.Btn(r, "Make", Ux.Kind.Primary, () => M.Send(new CItem("craft", rc.Id)), true, 10, new(14, 10));
        }
    }, () => Bag() + P.Slot + P.InHand + P.SuitOn + (int)P.SuitO2 + string.Join(",", BodyParts.Select(x => (int)World.Part(P, x.id))) + Pad.On);
    /// <summary>The pack's keys along the bottom: the mouse's, or the controller's.</summary>
    void PackKeys()
    {
        if (Pad.On) HubKeys((Pad.Name(JoyButton.A), "take, put"), (Pad.Name(JoyButton.X), "half"), (Pad.Name(JoyButton.Y), "move across"), (Pad.Name(JoyButton.RightShoulder), "use"), (Pad.Name(JoyButton.LeftShoulder), "drop"), (Pad.Name(JoyButton.RightStick), "track price"));
        else HubKeys(("F", "use"), ("R-CLICK", "half"), ("SHIFT", "move across"), ("1\u20139", "quick slot"), ("T", "track price"));
    }
}
