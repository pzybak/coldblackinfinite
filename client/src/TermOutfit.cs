using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The outfitter's terminal, as in the approved mockup: the pieces this station sells, and those that have to be earned, as cards; the one chosen on the player's own body at the right, in a colour of their choosing. What is bought goes to the locker aboard and takes no room.</summary>
public partial class Ui
{
    static readonly (string name, Sty[] parts)[] OfTabs = { ("Clothes", new[] { Sty.Top, Sty.Legs, Sty.Boots, Sty.Gear }), ("Accessories", new[] { Sty.Hat, Sty.Face, Sty.Neck }), ("Suit parts", new[] { Sty.Visor, Sty.Stripes, Sty.Crest, Sty.Bands }) };
    int _ofTab; string _ofPick = ""; int _ofCol = -1;
    /// <summary>What an outfitter shows of a tab: first what it sells and is not owned, then what is owned, then what must be earned.</summary>
    List<StylePiece> OfWares(int tab) => Styles.Special.Where(x => OfTabs[tab].parts.Contains(x.Part) && (x.Done != null || Styles.Sells(Sid, x))).OrderBy(x => x.Done != null && !P.Owned.Contains(x.Key) ? 2 : P.Owned.Contains(x.Key) ? 1 : 0).ToList();
    static Sty? OfColour(Sty part) => part switch { Sty.Top or Sty.Hat => Sty.TopMain, Sty.Legs => Sty.LegsMain, Sty.Boots => Sty.BootsMain, Sty.Gear => Sty.GearMain, Sty.Neck => Sty.NeckMain, Sty.Stripes => Sty.StripesColour, Sty.Crest => Sty.CrestColour, _ => null };
    static Color[] OfColours(Sty c) => c switch { Sty.BootsMain or Sty.GearMain => Figure.Straps, Sty.StripesColour => Figure.StripeColours, Sty.CrestColour => Figure.Bands, _ => Figure.Cloths };

    public void Outfitter(int tab = 0)
    {
        _ofTab = tab; _ofPick = ""; _ofCol = -1; var tabs = OfTabs.Select((t, i) => new TermTab(t.name, i == tab, () => Outfitter(i))).ToList();
        Term("outfitter" + tab, "Outfitter", OfFill, () => $"{string.Join(",", P.Owned.OrderBy(x => x))}|{P.Credits}|{Styles.Text(P.Style)}|{Pad.On}", tabs);
    }
    void OfFill()
    {
        var all = OfWares(_ofTab); var x = all.FirstOrDefault(q => q.Key == _ofPick) ?? all.FirstOrDefault(); _rig.On = x != null; if (x == null) { Ux.Text(_body, "Nothing in stock", 16, Ux.Muted); return; } _ofPick = x.Key; bool own = P.Owned.Contains(x.Key), suit = _ofTab == 2;
        var cols = Ux.Row(_body, 26); cols.SizeFlagsVertical = SizeFlags.ExpandFill; var left = new Control { CustomMinimumSize = new(656, 0), SizeFlagsVertical = SizeFlags.ExpandFill }; cols.AddChild(left); var hold = Ux.Col(null, 0); left.AddChild(hold); hold.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var list = Kept(HubBits.Scroll(hold, 0), "outfitter" + _ofTab); var g = new GridContainer { Columns = 4 }; g.AddThemeConstantOverride("h_separation", 14); g.AddThemeConstantOverride("v_separation", 14); list.AddChild(g); foreach (var q in all) OfCard(g, q, q == x); if (list.GetParent() is ScrollContainer sb) sb.GetVScrollBar().CustomMinimumSize = new(6, 0);
        cols.AddChild(new ColorRect { Color = Ux.Line, CustomMinimumSize = new(1, 0), MouseFilter = MouseFilterEnum.Ignore });
        // the piece on the player
        var look = P.Style.Copy(); look[x.Part] = x.N; var ck = OfColour(x.Part); if (ck is { } c0) { if (_ofCol < 0) _ofCol = look[c0]; look[c0] = _ofCol; } if (x.Part == Sty.Gear && Figure.GearOn(look[Sty.Top]) == "") look[Sty.Top] = 0; if (x.Part is Sty.Hat or Sty.Face) { } else if (!suit) { look[Sty.Hat] = 0; look[Sty.Face] = 0; }
        _rig.Wear(look, suit, suit && W.SynFor(P).Syn is { } y ? EmblemArt.Tex(y.Emblem, 256, true) : null); _rig.Heads(true); _rig.Frame(x.Part switch { Sty.Hat or Sty.Face => new(0.86f, 1.48f, 0.45f), Sty.Visor => new(1.0f, 1.62f, 0.4f), Sty.Crest => new(1.0f, 1.62f, 2.5f), Sty.Stripes or Sty.Bands => new(1.5f, 1.3f, 0.9f), _ => LookRig.Full }, Ux.Instant);
        var right = Ux.Row(cols, 22); right.SizeFlagsHorizontal = SizeFlags.ExpandFill; right.SizeFlagsVertical = SizeFlags.ExpandFill; var size = new Vector2(206, 540); var sc = GetViewport().GetScreenTransform().Scale.X; _rig.Vp.Size = new((int)(size.X * sc), (int)(size.Y * sc));
        var pic = new TextureRect { CustomMinimumSize = size, SizeFlagsVertical = SizeFlags.ShrinkCenter, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Texture = _rig.Vp.GetTexture(), MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.Drag, Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.PremultAlpha } }; bool drag = false; pic.GuiInput += e => { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } mb) drag = mb.Pressed; else if (e is InputEventMouseMotion mm && drag) _rig.Turn(mm.Relative.X * 0.012f); }; right.AddChild(pic);
        var v = Ux.Col(right, 16); v.SizeFlagsHorizontal = SizeFlags.ExpandFill; v.SizeFlagsVertical = SizeFlags.ExpandFill; var name = Ux.Caps(v, x.Name + x.Part switch { Sty.Visor => " visor", Sty.Stripes => " stripes", Sty.Crest => " on the helmet", Sty.Bands => " bands", _ => "" }, 17, Ux.Strong, 0.04f); name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        if (ck is { } c1) { LkCap(v, "Colour", Styles.Names[c1][_ofCol]); var was = _lk; _lk = look; LkSwatches(v, c1, OfColours(c1), n => { _ofCol = n; Refill(); }); _lk = was; }
        HubBits.Fill(v); if (!own && x.Price > 0) Ux.Money(v, x.Price, 28, P.Credits >= x.Price ? Ux.Amber : Ux.Bad, 600, "", 22, 8);
        if (!own && x.Done != null) { var r = Ux.Row(v, 8); Ux.Glyph(r, "lock", 16, Ux.Sub, 2.2f); Ux.Text(r, x.Need, 16, Ux.Sub); return; }
        if (own) { bool on = P.Style.Same(look); Ux.Btn(v, on ? "Worn" : "Wear", Ux.Kind.Grad, () => M.Send(new CStyle("set", "", Styles.Text(look))), !on, 12, new(30, 14), 0.16f); } else Ux.Btn(v, "Buy", Ux.Kind.Grad, () => M.Send(new CStyle("buy", x.Key)), P.Credits >= x.Price && !W.Refused(P), 12, new(30, 14), 0.16f);
    }
    /// <summary>A piece in the shop: its picture, its name, and its price, OWNED, or what earns it.</summary>
    void OfCard(Container p, StylePiece x, bool on)
    {
        bool own = P.Owned.Contains(x.Key), locked = !own && x.Done != null; var b = LkTile(p, "", LookIcons.Of(x.Part, x.N), 150, 232, on, false, () => { _ofPick = x.Key; _ofCol = -1; Refill(); }, "ware" + x.Part + x.N); foreach (var c in b.GetChildren()) { b.RemoveChild(c); c.QueueFree(); }
        if (LookIcons.Of(x.Part, x.N) is { } t) b.AddChild(new TextureRect { Position = new(3, 6), Size = new(144, 160), Texture = t, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore, Modulate = new(1, 1, 1, locked ? 0.4f : 1) });
        if (locked) b.AddChild(new GlyphRect { Glyph = "lock", Col = Ux.Sub, Stroke = 2.2f, Position = new(129, 8), Size = new(14, 14) }); var v = Ux.Col(null, 1); v.MouseFilter = MouseFilterEnum.Ignore; v.Position = new(12, 172); v.Size = new(130, 52); b.AddChild(v); Ux.Text(v, x.Name + (x.Part == Sty.Visor ? " visor" : x.Part == Sty.Bands ? " bands" : x.Part == Sty.Crest ? " on the helmet" : x.Part == Sty.Stripes ? " stripes" : ""), 15, on ? Ux.Light : new("e1e7ee"));
        if (own) Ux.Caps(v, "Owned", 9, Ux.Good, 0.14f); else if (locked) Ux.Text(v, x.Need, 14, Ux.Sub); else Ux.Money(v, x.Price, 16, new("e1e7ee"), 600, "", 12, 5);
    }
}

public abstract partial class HallView
{
    /// <summary>The outfitter's stand (art/outfit.py): its lit name, and on its screen what it sells here, one piece after another.</summary>
    void Outfitters()
    {
        foreach (var f in D.Fixtures.Where(f => f.Kind == Fx.Outfitter))
        {
            var c = f.Box.Center; var n = Models.Make("outfitter", _room[f.Room]); n.Position = new((float)c.X, (float)f.Box.Min.Y, (float)c.Z); n.Rotation = new(0, Mathf.Atan2((float)f.Face.X, (float)f.Face.Z), 0);
            n.AddChild(new Label3D { Text = "OUTFITTER", Font = Ux.Wide(48, 0.14f), FontSize = 48, PixelSize = 0.0022f, OutlineSize = 0, Modulate = new Color("ffe2b8") * 1.6f, Position = new(0, 2.078f, 0.3095f), DoubleSided = false });
            var wares = Styles.Special.Where(x => Styles.Sells(Site.Id, x)).ToArray(); int at = 0; var made = Live.Make(n, new Transform3D(Basis.Identity, new(0.37f, 1.47f, 0.2915f)), 0.51f, 0.78f, 408, 624, p =>
            {
                p.R(0, 0, 408, 624, new Color("0b1016")); if (wares.Length == 0) return; var x = wares[at++ / 24 % wares.Length]; if (LookIcons.Of(x.Part, x.N) is { } t) p.DrawTextureRect(t, new(34, 40, 340, 378), false); p.R(0, 470, 408, 1, Ux.Line);
                p.T(Ux.Reg, x.Name, 34, 520, 34, Ux.Strong); p.T(Ux.Semi, Ux.Cr(x.Price) + " cr", 34, 572, 34, Ux.Amber);
            }); _screens.Add((made, f.Room));
        }
    }
}
