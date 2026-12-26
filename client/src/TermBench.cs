using Godot; using ColdBlack.Sim; using ColdBlack.Sim.Computer;
namespace ColdBlack.Client;

/// <summary>The workbench (mockups BenchCode and BenchDebug), in the terminals' frame with three tabs. Code: the machines it reaches and the files on disk at the left, the editor at the right with the language,
/// and under it what the last build said, Restore stock, Save, and Build and load. Debugger: Pause, Step, Run, Reset and a breakpoint; the program around the counter, the registers (those the last step changed lit), the flags, and memory from an address.
/// Data cables: what each of a ship computer's ports is wired to, and the register map. How the chosen machine is doing shows at the top right.</summary>
public partial class Ui
{
    int _comp; string _lang = "lc", _src = "", _file = "program.lc", _result = ""; bool _ok; CodeEdit? _edit; Label? _res; GlyphRect? _resTick; Control? _dirty; string? _saved; internal string _tab = "code"; int _mem = 0x1400, _disFrom = -1;
    ushort[] _regsNow = new ushort[10], _regsWas = new ushort[10]; int _regsPc = -1;
    const string Sample = "// Runs on the ship computer. Load it, leave with ESC, type: run\n// The register map is on the Data cables tab.\n\nvoid watch() {\n    // called ten times a second in the background\n    if (in(6*256 + 2) & 1) out(6*256 + 1, 1);   // leak: sound the buzzer\n    else out(6*256 + 1, 0);\n}\n\nvoid main() {\n    print(\"battery \"); printn(in(1*256 + 25)); print(\" %\\n\");\n    background(&watch);\n}\n";
    static readonly Color CodeBack = new("06090d"), KeyCol = new("ffb35c"), FnCol = new("7fb8e0"), NumCol = new("ffe08a"), StrCol = new("9fe0b5"), RemCol = new("5d6b7c"), Words = new("a8e6c0"), Row1 = new("e1e7ee");
    public void Workbench() { if (_src == "") _src = Sample; Bench(); }
    void Bench()
    {
        var cs = Comps(); if (cs.Length == 0) { Close(); return; } if (_comp >= cs.Length) _comp = 0; var c = cs[_comp];
        TermTab Tab(string id, string n) => new(n, _tab == id, () => { Keep(); _tab = id; Bench(); });
        var where = W.TermModule(P) is { } bm ? World.CompOf(bm).Name : Aboard?.Name ?? "";
        Term("workbench", "Workbench", () => { _edit = null; _res = null; _resTick = null; _dirty = null; if (_tab == "debug") BenchDebug(); else if (_tab == "bus") BenchCables(); else BenchCode(); },
            () => _tab + (_tab == "bus" ? string.Join(",", Comps() is { Length: > 0 } q && _comp < q.Length ? q[_comp].Wiring : Array.Empty<string>()) : "") + "|" + _comp,
            new[] { Tab("code", "Code"), Tab("debug", "Debugger"), Tab("bus", "Data cables") }, BenchState, "", Ux.Amber, false, $"{where} · {(_tab == "code" ? "Workshop" : c.Name)}", "chip");
    }
    /// <summary>How the chosen machine is doing, at the top right: running in green, paused in amber, halted or faulted.</summary>
    void BenchState(HBoxContainer h) => h.AddChild(new Drawn { CustomMinimumSize = new(380, 24), Live = true, D = d =>
    {
        if (M.W == null || Comps() is not { Length: > 0 } cs || _comp >= cs.Length) return; var c = cs[_comp]; var u = c.Cpu;
        var (t, col, dot) = u.Fault != null ? ("Fault: " + u.Fault, Ux.Bad, false) : u.Halted ? ("Halted", Ux.Muted, false) : u.Paused ? ((u.Breaks.Contains(u.PC) ? "Paused at breakpoint " : "Paused at ") + $"0x{u.PC:X4}", Ux.Light, false) : (c.Name + " running", SensorPlot.Green, true);
        float w = Ux.Reg.GetStringSize(t, HorizontalAlignment.Left, -1, 15).X, x = d.Size.X - w; d.DrawString(Ux.Reg, new(x, 17), t, HorizontalAlignment.Left, -1, 15, col);
        var dc = u.Fault != null ? Ux.Bad : u.Halted ? Ux.Muted : u.Paused ? Ux.Amber : SensorPlot.Green; if (dot) { d.DrawCircle(new(x - 12, 12), 6, Ux.A(dc, 0.25f)); d.DrawCircle(new(x - 12, 12), 4, dc); } else d.DrawRect(new(x - 16, 8, 8, 8), dc);
    } });

    // ---- code
    void BenchCode()
    {
        var cs = Comps(); var main = Ux.Row(_body, 28); main.SizeFlagsVertical = SizeFlags.ExpandFill;
        var a = Ux.Col(main, 8); a.CustomMinimumSize = new(250, 0); Machines(a, cs);
        var fh = Ux.Row(a, 8); fh.AddThemeConstantOverride("separation", 8); HubBits.Gap(a, 0); Ux.Caps(fh, "Files", 11, Ux.Muted, 0.16f).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Ux.IconBtn(fh, "plus", "New file", () => { Keep(); int n = 1; while (System.IO.File.Exists(Path($"new{n}.lc"))) n++; _file = $"new{n}.lc"; _src = ""; _lang = "lc"; _saved = null; Bench(); }, Ux.Kind.Secondary, 30);
        var list = HubBits.Scroll(a, 4); if (!System.IO.Directory.EnumerateFiles(Main.CodeDir).Any()) Ux.Para(list, "No files yet. Save writes this one.", 14, Ux.Faint); foreach (var f in System.IO.Directory.GetFiles(Main.CodeDir).Select(System.IO.Path.GetFileName).OfType<string>().OrderBy(x => x))
        {
            bool on = f == _file; var it = Ux.Item(list, on, () => { Keep(); try { _src = System.IO.File.ReadAllText(Path(f)); _saved = _src; _file = f; _lang = f.EndsWith(".asm") ? "asm" : "lc"; Bench(); } catch (Exception e) { BuildResult(e.Message, false); } }, null, new(12, 8));
            var r = Ux.Row(it, 10); var ink = on ? Ux.Light : Ux.Sub; Ux.Glyph(r, "file", 15, ink, 1.8f); TermBits.Trim(Ux.Text(r, f, 16, ink)); Ux.Text(r, f.EndsWith(".asm") ? "ASM" : "LC", 13, Ux.Faint);
        }
        var stock = Ux.Btn(a, "Open stock source", Ux.Kind.Secondary, () => { Keep(); var c = cs[_comp]; var asset = c.Device == "base" ? "basecore.lc" : _comp == 0 ? "latticeos.asm" : "interlock.lc"; _src = Ship.Asset(asset); _lang = asset.EndsWith(".asm") ? "asm" : "lc"; _file = "my-" + asset; _saved = null; Bench(); }, true, 10, new(14, 10));
        stock.SizeFlagsHorizontal = SizeFlags.Fill;

        var b = Ux.Col(main, 10); b.SizeFlagsHorizontal = SizeFlags.ExpandFill; var top = Ux.Row(b, 12);
        var fn = new LineEdit { Text = _file, Flat = true, TooltipText = "The file's name: Save writes it" }; fn.AddThemeFontOverride("font", Ux.Semi); fn.AddThemeFontSizeOverride("font_size", 18); fn.AddThemeColorOverride("font_color", Ux.Strong); fn.AddThemeStyleboxOverride("normal", new StyleBoxEmpty()); fn.AddThemeStyleboxOverride("focus", new CutBox(Ux.Inset, Ux.Line, 6, 6, 2));
        void Wide() => fn.CustomMinimumSize = new(Math.Max(60, Ux.Semi.GetStringSize(fn.Text, HorizontalAlignment.Left, -1, 18).X + 14), 0); Wide();   /* as wide as the name, so the unsaved dot sits beside it */
        fn.TextChanged += x => { _file = x; _saved = null; Wide(); Dirty(); }; top.AddChild(fn);
        var dot = new Drawn { CustomMinimumSize = new(8, 8), SizeFlagsVertical = SizeFlags.ShrinkCenter, TooltipText = "Not saved", MouseFilter = MouseFilterEnum.Pass, D = d => d.DrawCircle(new(4, 4), 3.5f, Ux.Amber) }; top.AddChild(dot); _dirty = dot; Ux.Spring(top);
        var lg = Ux.Row(top, 2); foreach (var (id, n) in new[] { ("lc", "LC"), ("asm", "Assembly") }) { var lb = Ux.Btn(lg, n, Ux.Kind.Ghost, () => { Keep(); _lang = id; Bench(); }, true, 9, new(14, 7)); if (_lang == id) Lit(lb, 14, 7); else Off(lb, 14, 7); }
        _edit = new CodeEdit { Text = _src, SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill, GuttersDrawLineNumbers = true, IndentUseSpaces = true, IndentAutomatic = true, HighlightCurrentLine = true, SyntaxHighlighter = Hl(_lang), CaretBlink = true };
        CodeLook(_edit); _edit.TextChanged += () => { if (_edit != null && IsInstanceValid(_edit)) _src = _edit.Text; Dirty(); }; b.AddChild(_edit); Dirty();
        var foot = Ux.Row(b, 10); var rr = Ux.Row(foot, 8); rr.SizeFlagsHorizontal = SizeFlags.ExpandFill; _resTick = Ux.Glyph(rr, "tick", 16, SensorPlot.Green, 2.2f); _res = TermBits.Trim(Ux.Text(rr, _result, 15, _ok ? SensorPlot.Green : Ux.Bad)); _resTick.Visible = _ok && _result != "";
        Ux.Btn(foot, "Restore stock", Ux.Kind.Danger, () => M.Send(new CFlash(_comp, "", "stock")), true, 10, new(16, 11));
        Ux.Btn(foot, "Save", Ux.Kind.Secondary, Save, true, 10, new(18, 11)); var go = Ux.Btn(foot, "Build and load", Ux.Kind.Grad, Build, true, 10, new(22, 11)); HubBits.Glow(go);
        Ux.Keys(_body, new[] { ("Ctrl S", "save"), ("F5", "build and load"), ("Esc", "close") });
    }
    /// <summary>The machines the workbench reaches, each a card with its name, its tier, and what it runs.</summary>
    void Machines(Container p, Computer_[] cs)
    {
        Ux.Caps(p, "Machines", 11, Ux.Muted, 0.16f);
        for (int i = 0; i < cs.Length; i++)
        {
            int k = i; var c = cs[i]; bool on = i == _comp; var it = Ux.Item(p, on, () => { Keep(); _comp = k; _disFrom = -1; Bench(); }, null, new(14, 10)); var v = Ux.Col(it, 2); var r = Ux.Row(v, 8);
            TermBits.Trim(Ux.Text(r, c.Name, 17, on ? Ux.Light : Row1, 600)); var chip = Ux.Chip(r, c.Cpu.TierName, Ux.Info, 8); chip.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            bool mine = c.Source != ""; Ux.Text(v, c.Device == "base" ? (mine ? "Your program from power-up" : "Stock shell") : i == 0 ? (!mine ? "LatticeOS" : c.Lang == "lc" ? "LatticeOS · your program at 0x1400" : "Your own system") : mine ? "Your firmware" : "Stock firmware", 14, Ux.Muted);
        }
    }
    /// <summary>The editor in the mockup's colours: near-black, a thin rim, the mono face at 16 with 25 px lines, line numbers dim and the current line faintly amber.</summary>
    static void CodeLook(TextEdit e)
    {
        var box = new CutBox(CodeBack, Ux.Line, Ux.ItemCut, 8, 14); e.AddThemeStyleboxOverride("normal", box); e.AddThemeStyleboxOverride("focus", box.With(x => x.Edge = Ux.Edge)); e.AddThemeFontOverride("font", Type.Mono); e.AddThemeFontSizeOverride("font_size", 16); e.AddThemeConstantOverride("line_spacing", 6);
        e.AddThemeColorOverride("font_color", Ux.Body); e.AddThemeColorOverride("line_number_color", new("3f4a58")); e.AddThemeColorOverride("current_line_color", Ux.A(Ux.Amber, 0.06f)); e.AddThemeColorOverride("caret_color", Ux.Light); e.AddThemeColorOverride("selection_color", Ux.A(Ux.Info, 0.25f)); e.AddThemeColorOverride("background_color", CodeBack);
    }
    static CodeHighlighter Hl(string lang)
    {
        var h = new CodeHighlighter { NumberColor = NumCol, SymbolColor = Ux.Body, FunctionColor = FnCol, MemberVariableColor = Ux.Body }; foreach (var k in "int void if else while for return break continue irq".Split(' ').Concat(Enum.GetNames<Op>().Select(x => x.ToLower()))) h.AddKeywordColor(k, KeyCol);
        h.AddColorRegion("//", "", RemCol, true); if (lang == "asm") h.AddColorRegion(";", "", RemCol, true); h.AddColorRegion("\"", "\"", StrCol); return h;
    }
    void Dirty() { if (_dirty != null && IsInstanceValid(_dirty)) _dirty.Visible = _saved == null || _saved != _src; }
    void Save() { Keep(); try { System.IO.File.WriteAllText(Path(_file), _src); _saved = _src; BuildResult("Saved " + System.IO.Path.GetFileName(Path(_file)), true); Bench(); } catch (Exception e) { BuildResult(e.Message, false); } }
    void Build() { Keep(); M.Send(new CFlash(_comp, _src, _lang)); }
    /// <summary>The workbench's keys: Ctrl S saves, F5 builds and loads (on the debugger, runs), F10 steps.</summary>
    public bool BenchKey(InputEventKey k)
    {
        if (Current != "workbench") return false; var key = k.Keycode;
        if (key == Key.S && k.CtrlPressed && _tab == "code") Save(); else if (key == Key.F5) { if (_tab == "debug") M.Send(new CDebug(_comp, "run")); else if (_tab == "code") Build(); else return false; } else if (key == Key.F10 && _tab == "debug") M.Send(new CDebug(_comp, "step")); else return false; return true;
    }

    // ---- debugger
    void BenchDebug()
    {
        var cs = Comps(); var u = cs[_comp].Cpu; var bar = Ux.Row(_body, 6);
        foreach (var (t, g, cmd) in new[] { ("Pause", "pause", "pause"), ("Step", "step", "step"), ("Run", "play", "run"), ("Reset", "reset", "reset") })
        { var b = Ux.Btn(bar, t, Ux.Kind.Secondary, () => M.Send(new CDebug(_comp, cmd)), true, 10, new(16, 10)); b.Icon = Ux.Glyph(g); b.AddThemeConstantOverride("icon_max_width", 13); b.AddThemeConstantOverride("h_separation", 8); if (cmd == "pause" && u.Paused) Lit(b, 16, 10); }
        Ux.Spring(bar); Ux.Caps(bar, "Breakpoint", 9, Ux.Muted, 0.14f); var bp = Field(bar, $"0x{(u.Breaks.Count > 0 ? u.Breaks.Max() : u.PC):X4}", 96);
        Ux.Btn(bar, "Toggle", Ux.Kind.Secondary, () => { if (Hex(bp.Text) is { } v) M.Send(new CDebug(_comp, "break", v)); }, true, 10, new(14, 10));
        var main = Ux.Row(_body, 24); main.SizeFlagsVertical = SizeFlags.ExpandFill;
        var a = Ux.Col(main, 8); a.CustomMinimumSize = new(430, 0); Ux.Caps(a, "Program", 11, Ux.Muted, 0.16f); a.AddChild(new Drawn { SizeFlagsVertical = SizeFlags.ExpandFill, Live = true, D = Program });
        var b2 = Ux.Col(main, 8); b2.CustomMinimumSize = new(250, 0); Ux.Caps(b2, "Registers", 11, Ux.Muted, 0.16f); b2.AddChild(new Drawn { CustomMinimumSize = new(250, 5 * 51 - 6), Live = true, D = Registers });
        HubBits.Gap(b2, 2); Ux.Caps(b2, "Flags", 11, Ux.Muted, 0.16f); b2.AddChild(new Drawn { CustomMinimumSize = new(250, 30), Live = true, D = Flags });
        var c = Ux.Col(main, 8); c.SizeFlagsHorizontal = SizeFlags.ExpandFill; var mh = Ux.Row(c, 10); Ux.Caps(mh, "Memory", 11, Ux.Muted, 0.16f).SizeFlagsHorizontal = SizeFlags.ExpandFill; Ux.Text(mh, "from", 14, Ux.Muted);
        var mm = Field(mh, $"0x{_mem:X4}", 90); mm.TextChanged += x => { if (Hex(x) is { } v) _mem = v; }; c.AddChild(new Drawn { SizeFlagsVertical = SizeFlags.ExpandFill, Live = true, D = Memory });
        Ux.Keys(_body, new[] { ("F10", "step"), ("F5", "run"), ("Esc", "close") });
    }
    /// <summary>A small button in the dark segment look, for the one of a pair not chosen.</summary>
    static void Off(Button b, float px, float py)
    {
        var off = new CutBox { Fill = Ux.Seg, ContentMarginLeft = px, ContentMarginRight = px, ContentMarginTop = py, ContentMarginBottom = py }; foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(s, s == "normal" ? off : off.With(x => x.Fill = new("1b2430")));
        foreach (var s in new[] { "font_color", "font_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(s, Ux.Muted); b.AddThemeColorOverride("font_hover_color", Ux.Body);
    }
    /// <summary>A button lit amber: the chosen one of a pair, or Pause while the machine is paused.</summary>
    static void Lit(Button b, float px, float py)
    {
        var on = new CutBox { Fill = Ux.A(Ux.Amber, 0.14f), ContentMarginLeft = px, ContentMarginRight = px, ContentMarginTop = py, ContentMarginBottom = py }; foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(s, on);
        foreach (var s in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_focus_color" }) b.AddThemeColorOverride(s, Ux.Light);
    }
    /// <summary>A small sunken text field in the mono face, as the breakpoint's and memory's.</summary>
    static LineEdit Field(Container p, string text, float w)
    {
        var e = new LineEdit { Text = text, CustomMinimumSize = new(w, 0), SizeFlagsVertical = SizeFlags.ShrinkCenter }; var box = new CutBox(new("070a0e"), Ux.Line, Ux.ItemCut, 10, 7); e.AddThemeStyleboxOverride("normal", box); e.AddThemeStyleboxOverride("focus", box.With(x => x.Edge = Ux.A(Ux.Amber, 0.6f)));
        e.AddThemeFontOverride("font", Type.Mono); e.AddThemeFontSizeOverride("font_size", 15); e.AddThemeColorOverride("font_color", Row1); p.AddChild(e); return e;
    }
    Cpu? BenchCpu => M.W != null && Comps() is { Length: > 0 } cs && _comp < cs.Length ? cs[_comp].Cpu : null;
    static void Well(Drawn d) => Ux.Box(d.GetCanvasItem(), new(Vector2.Zero, d.Size), new CutBox { Fill = CodeBack, Edge = Ux.Line });
    /// <summary>The program around the counter, disassembled: it stays put while the counter is inside it, and starts again at the counter when it leaves. The counter's line is lit, breakpoints are red dots.</summary>
    void Program(Drawn d)
    {
        Well(d); if (BenchCpu is not { } u) return; int rows = (int)((d.Size.Y - 20) / 26); var addrs = new List<(ushort a, string t)>();
        void Fill(int from) { addrs.Clear(); ushort a = (ushort)from; for (int i = 0; i < rows; i++) { var (t, n) = Assembler.Disasm(u.Read, a); addrs.Add((a, t)); a += (ushort)Math.Max(1, n); } }
        if (_disFrom < 0) _disFrom = u.PC; Fill(_disFrom); if (!addrs.Any(x => x.a == u.PC) || addrs.Count > 2 && addrs[^1].a == u.PC) { _disFrom = u.PC; Fill(_disFrom); }
        var mono = Type.Mono; for (int i = 0; i < addrs.Count; i++)
        {
            var (a, t) = addrs[i]; float y = 10 + i * 26; bool cur = a == u.PC; if (cur) { d.DrawRect(new(0, y, d.Size.X, 26), Ux.A(Ux.Amber, 0.10f)); d.DrawRect(new(0, y, 2, 26), Ux.Amber); }
            if (u.Breaks.Contains(a)) d.DrawCircle(new(20, y + 13), 4, new("ff5a3c")); int sp = t.IndexOf(' '); string op = sp < 0 ? t : t[..sp], arg = sp < 0 ? "" : t[(sp + 1)..].Trim();
            d.DrawString(mono, new(38, y + 19), $"{a:X4}", HorizontalAlignment.Left, -1, 15, cur ? Ux.Light : TermBits.Off); d.DrawString(mono, new(108, y + 19), op, HorizontalAlignment.Left, -1, 15, cur ? Ux.Light : KeyCol); d.DrawString(mono, new(176, y + 19), arg, HorizontalAlignment.Left, d.Size.X - 186, 15, Ux.Sub);
        }
    }
    /// <summary>R0 to R7, PC and SP in two columns of cut cells; those the last step changed are lit amber while the machine is stopped.</summary>
    void Registers(Drawn d)
    {
        if (BenchCpu is not { } u) return; var now = u.R.Concat(new[] { u.PC, u.SP }).ToArray(); if (u.PC != _regsPc) { _regsWas = _regsNow; _regsNow = now; _regsPc = u.PC; } else _regsNow = now; bool still = u.Paused || u.Halted || u.Fault != null;
        float cw = (d.Size.X - 6) / 2; for (int i = 0; i < 10; i++)
        {
            var r = new Rect2(i % 2 * (cw + 6), i / 2 * 51, cw, 45); bool ch = still && _regsNow[i] != _regsWas[i]; Ux.Box(d.GetCanvasItem(), r, new CutBox { Fill = ch ? Ux.A(Ux.Amber, 0.08f) : Ux.Inset, Edge = ch ? Ux.A(Ux.Amber, 0.4f) : new("1c2430") });
            d.DrawString(Ux.Wide(8, 0.14f), r.Position + new Vector2(10, 15), i < 8 ? $"R{i}" : i == 8 ? "PC" : "SP", HorizontalAlignment.Left, -1, 8, Ux.Faint); d.DrawString(Type.Mono, r.Position + new Vector2(10, 37), $"{_regsNow[i]:X4}", HorizontalAlignment.Left, -1, 18, ch ? Ux.Light : Row1);
        }
    }
    /// <summary>The flags, each lit green when set: zero, carry, negative, overflow, and interrupts on.</summary>
    void Flags(Drawn d)
    {
        if (BenchCpu is not { } u) return; var f = new[] { ("Z", u.Z), ("C", u.C), ("N", u.N), ("V", u.V), ("I", u.IE) }; float w = (d.Size.X - 6 * (f.Length - 1)) / f.Length;
        for (int i = 0; i < f.Length; i++) { var (n, on) = f[i]; var r = new Rect2(i * (w + 6), 0, w, 30); Ux.Box(d.GetCanvasItem(), r, new CutBox { Fill = on ? Ux.A(SensorPlot.Green, 0.12f) : Ux.Inset }); d.DrawString(Type.Mono, new(r.Position.X, 21), n, HorizontalAlignment.Center, w, 15, on ? SensorPlot.Green : TermBits.Off); }
    }
    /// <summary>Memory from the address asked, eight words a row.</summary>
    void Memory(Drawn d)
    {
        Well(d); if (BenchCpu is not { } u) return; int rows = (int)((d.Size.Y - 20) / 26);
        for (int r = 0; r < rows; r++) { ushort a = (ushort)(_mem + r * 8); float y = 10 + r * 26 + 19; d.DrawString(Type.Mono, new(14, y), $"{a:X4}", HorizontalAlignment.Left, -1, 15, Ux.Faint); d.DrawString(Type.Mono, new(66, y), string.Join(" ", Enumerable.Range(0, 8).Select(i => $"{u.Read((ushort)(a + i)):X4}")), HorizontalAlignment.Left, -1, 15, Words); }
    }

    // ---- data cables
    void BenchCables()
    {
        var cs = Comps(); var c = cs[_comp]; var main = Ux.Row(_body, 28); main.SizeFlagsVertical = SizeFlags.ExpandFill; var a = Ux.Col(main, 8); a.CustomMinimumSize = new(250, 0); Machines(a, cs);
        var b = Ux.Col(main, 10); b.SizeFlagsHorizontal = SizeFlags.ExpandFill; var list = HubBits.Scroll(b, 10);
        if (c.Device == "base") { Ux.Caps(list, "Data bus", 11, Ux.Muted, 0.16f); Ux.Para(list, "A base computer's ports are wired to its base for good. A program flashed here is the whole machine: main() starts at power-up, in place of the stock shell, and Restore stock puts the shell back.", 15); MapText(list, BaseBus.Map); }
        else
        {
            Ux.Caps(list, "Ports", 11, Ux.Muted, 0.16f); Ux.Para(list, "A program can only reach what its ports are wired to.", 15); var opts = ShipBus.Devices.Append("nothing").ToArray();
            for (int i = 0; i < Math.Min(8, c.Wiring.Length); i++) { int pi = i; var r = Ux.Row(list, 14); Fix(Ux.Caps(r, $"Port {i}", 9, Ux.Faint, 0.14f), 60); int on = Array.IndexOf(opts, c.Wiring[i] == "" ? "nothing" : c.Wiring[i]); Ux.Segments(r, opts, on, d => M.Send(new CDebug(_comp, "wire", pi << 8 | (d < ShipBus.Devices.Length ? d : ShipBus.Devices.Length))), 0, 9); }
            Ux.Caps(list, "Registers", 11, Ux.Muted, 0.16f); MapText(list, ShipBus.Map); Ux.Caps(list, "Instructions", 11, Ux.Muted, 0.16f);
            MapText(list, "mov ld st push pop  add adc sub sbc mul div mod sdiv neg  and or xor not shl shr sar  cmp tst\njmp jz jnz jc jnc jn jnn jl jge jg jle call ret  in out  int iret ei di  ldsp stsp  nop wait halt\nmov r0, 5    ld r1, [r0+2]    st [label], r1    in r0, 0x0119    out 0x0000, r0    .org .word .asciz .space .equ");
        }
        Ux.Keys(_body, new[] { ("Esc", "close") });
    }
    static void MapText(Container p, string s) { var l = Ux.Text(p, s, 13, Words); l.AddThemeFontOverride("font", Type.Mono); }

    /// <summary>The computers the workbench reaches from here: the base computer the player is at, or the ship they are in.</summary>
    Computer_[] Comps() => W.TermModule(P) is { } bm ? new[] { World.CompOf(bm) } : W.RoomOf(P).ship?.Computers ?? Array.Empty<Computer_>();
    static int? Hex(string s) { try { s = s.Trim(); return s.StartsWith("0x") ? Convert.ToInt32(s[2..], 16) & 0xFFFF : int.Parse(s) & 0xFFFF; } catch { return null; } } static string Path(string f) => System.IO.Path.Combine(Main.CodeDir, System.IO.Path.GetFileName(f.Trim()) is { Length: > 0 } n ? n : "program.lc"); void Keep() { if (_edit != null && IsInstanceValid(_edit)) _src = _edit.Text; }
    public void BuildResult(string t, bool ok) { _result = t; _ok = ok; if (_res != null && IsInstanceValid(_res)) { _res.Text = t; _res.AddThemeColorOverride("font_color", ok ? SensorPlot.Green : Ux.Bad); } if (_resTick != null && IsInstanceValid(_resTick)) _resTick.Visible = ok && t != ""; }
}
