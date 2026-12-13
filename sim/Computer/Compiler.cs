using System.Text;
namespace ColdBlack.Sim.Computer;

/// <summary>
/// LC: the small C-like language. One type (16-bit int, also used as a pointer), arrays, strings (one char per word),
/// functions, if/else/while/for/break/continue/return, the usual operators. Compiles to the same assembly players write by hand.
/// Built-ins: in(addr) out(addr,v) wait() enable() disable() putc(c) print(s) printn(n) key() background(&amp;fn).
/// "irq(n) name() { }" declares an interrupt handler in a bare (PLC) image.
/// </summary>
public class Compiler
{
    public const int OsProgramOrigin = 0x1400, OsHook = 0x1000;
    enum T { Id, Num, Str, Sym, End }
    record struct Tok(T K, string S, int V, int Line);
    readonly List<Tok> _t = new(); int _p, _depth, _label;
    readonly StringBuilder _o = new(), _data = new();
    readonly Dictionary<string, bool> _globals = new();     // name -> is array
    readonly Dictionary<string, int> _funcs = new();
    readonly List<(string n, int args, int line)> _calls = new();
    readonly Dictionary<int, string> _irqs = new();
    Dictionary<string, (int off, bool arr)> _loc = new(); int _locals, _maxLoc;
    readonly Stack<(string brk, string cont)> _loops = new();
    readonly HashSet<string> _used = new();
    static readonly Dictionary<string, int> Builtins = new() { ["in"] = 1, ["out"] = 2, ["wait"] = 0, ["enable"] = 0, ["disable"] = 0, ["putc"] = 1, ["print"] = 1, ["printn"] = 1, ["key"] = 0, ["background"] = 1 };

    /// <param name="bare">true: a complete image starting at address 0 (PLCs). false: a program the stock OS starts with RUN.</param>
    public static string ToAsm(string src, bool bare) => new Compiler().Go(src, bare);

    string Go(string src, bool bare)
    {
        if (src.Length > Assembler.MaxSource) throw new BuildError(0, "source too large");
        Lex(src);
        while (Cur.K != T.End) TopLevel();
        foreach (var (n, args, line) in _calls)
            if (!_funcs.TryGetValue(n, out var have)) throw new BuildError(line, $"no function called '{n}'");
            else if (have != args) throw new BuildError(line, $"{n}() takes {have} argument(s), not {args}");
        if (!_funcs.TryGetValue("main", out var m)) throw new BuildError(Cur.Line, "there is no main()"); if (m != 0) throw new BuildError(0, "main() takes no arguments");
        var b = new StringBuilder();
        if (bare)
        {
            b.AppendLine(".org 0"); b.Append(".word __start"); for (int i = 1; i < 16; i++) b.Append(_irqs.TryGetValue(i, out var f) ? $", __irq_{f}" : ", 0"); b.AppendLine();
            b.AppendLine("__start: call f_main\n__end: wait\n jmp __end");
            foreach (var f in _irqs.Values) b.AppendLine($"__irq_{f}: push r0\n push r1\n push r2\n push r3\n push r5\n call f_{f}\n pop r5\n pop r3\n pop r2\n pop r1\n pop r0\n iret");
        }
        else { if (_irqs.Count > 0) throw new BuildError(0, "irq handlers need a bare PLC image; under the OS use background(&fn)"); b.AppendLine($".org 0x{OsProgramOrigin:X}\n jmp f_main"); }
        b.Append(_o);
        if (_used.Contains("print")) b.AppendLine("__print: ld r1, [r0]\n cmp r1, 0\n jz __pr_e\n out 0x0000, r1\n add r0, 1\n jmp __print\n__pr_e: ret");
        if (_used.Contains("printn")) b.AppendLine("__printn: cmp r0, 0\n jge __pn_p\n mov r1, '-'\n out 0x0000, r1\n neg r0\n__pn_p: mov r2, 0\n__pn_d: mov r1, r0\n mod r1, 10\n push r1\n add r2, 1\n div r0, 10\n cmp r0, 0\n jnz __pn_d\n__pn_o: pop r1\n add r1, '0'\n out 0x0000, r1\n sub r2, 1\n jnz __pn_o\n ret");
        b.Append(_data); return b.ToString();
    }

    // ---- lexer ----
    static readonly string[] Syms = { "<<=", ">>=", "==", "!=", "<=", ">=", "&&", "||", "<<", ">>", "+=", "-=", "*=", "/=", "%=", "&=", "|=", "^=", "++", "--" };
    void Lex(string s)
    {
        int i = 0, ln = 1;
        while (i < s.Length)
        {
            char c = s[i];
            if (c == '\n') { ln++; i++; } else if (char.IsWhiteSpace(c)) i++;
            else if (c == '/' && i + 1 < s.Length && s[i + 1] == '/') { while (i < s.Length && s[i] != '\n') i++; }
            else if (c == '/' && i + 1 < s.Length && s[i + 1] == '*') { i += 2; while (i + 1 < s.Length && !(s[i] == '*' && s[i + 1] == '/')) { if (s[i] == '\n') ln++; i++; } i += 2; }
            else if (char.IsLetter(c) || c == '_') { int st = i; while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_')) i++; _t.Add(new(T.Id, s[st..i], 0, ln)); }
            else if (char.IsDigit(c))
            {
                int st = i; while (i < s.Length && char.IsLetterOrDigit(s[i])) i++; var t = s[st..i]; long v;
                try { v = t.StartsWith("0x") || t.StartsWith("0X") ? Convert.ToInt64(t[2..], 16) : long.Parse(t); } catch { throw new BuildError(ln, $"bad number '{t}'"); }
                if (v > 65535) throw new BuildError(ln, $"{t} does not fit in 16 bits"); _t.Add(new(T.Num, t, (int)v, ln));
            }
            else if (c == '"' || c == '\'')
            {
                var b = new StringBuilder(); int l0 = ln; i++;
                while (true)
                {
                    if (i >= s.Length || s[i] == '\n') throw new BuildError(l0, "unterminated text"); if (s[i] == c) break;
                    if (s[i] == '\\' && i + 1 < s.Length) { i++; b.Append(s[i] switch { 'n' => '\n', 't' => '\t', '0' => '\0', var x => x }); } else b.Append(s[i]); i++;
                }
                i++; if (c == '"') _t.Add(new(T.Str, b.ToString(), 0, ln)); else if (b.Length == 1) _t.Add(new(T.Num, b.ToString(), b[0], ln)); else throw new BuildError(ln, "a 'c' literal holds one character");
            }
            else
            {
                var m = Syms.FirstOrDefault(x => string.CompareOrdinal(s, i, x, 0, x.Length) == 0) ?? (("+-*/%&|^~!<>=(){}[];,".Contains(c)) ? c.ToString() : throw new BuildError(ln, $"unexpected character '{c}'"));
                _t.Add(new(T.Sym, m, 0, ln)); i += m.Length;
            }
            if (_t.Count > 60000) throw new BuildError(ln, "program too large");
        }
        _t.Add(new(T.End, "end of file", 0, ln));
    }
    Tok Cur => _t[_p];
    Tok Next() => _t[_p < _t.Count - 1 ? _p++ : _p];
    bool Is(string s) => Cur.K is T.Sym or T.Id && Cur.S == s;
    bool Eat(string s) { if (!Is(s)) return false; Next(); return true; }
    void Want(string s) { if (!Eat(s)) throw new BuildError(Cur.Line, $"expected '{s}' before '{Cur.S}'"); }
    string Name() { if (Cur.K != T.Id) throw new BuildError(Cur.Line, $"expected a name, got '{Cur.S}'"); return Next().S; }
    void E(string s) => _o.Append(' ').AppendLine(s);
    void L(string s) => _o.Append(s).AppendLine(":");
    string New() => $"L{_label++}";

    // ---- declarations ----
    int Const()
    {
        bool n = Eat("-"); if (Cur.K != T.Num) throw new BuildError(Cur.Line, "expected a constant"); var v = Next().V; return n ? -v & 0xFFFF : v;
    }
    void TopLevel()
    {
        int ln = Cur.Line;
        if (Is("irq")) { Next(); Want("("); int n = Const(); Want(")"); if (n is < 1 or > 15) throw new BuildError(ln, "irq number must be 1-15"); var f = Name(); if (!_irqs.TryAdd(n, f)) throw new BuildError(ln, $"irq {n} already has a handler"); Func(f, ln); return; }
        if (!Eat("int") && !Eat("void")) throw new BuildError(ln, $"expected a declaration, got '{Cur.S}'");
        Eat("*"); var name = Name(); if (Is("(")) { Func(name, ln); return; }
        while (true)
        {
            if (_globals.ContainsKey(name) || Builtins.ContainsKey(name)) throw new BuildError(ln, $"'{name}' is already defined");
            if (Eat("["))
            {
                int n = Is("]") ? 0 : Const(); Want("]"); var init = new List<int>();
                if (Eat("=")) { if (Cur.K == T.Str) { foreach (var c in Next().S) init.Add(c); init.Add(0); } else { Want("{"); while (!Eat("}")) { init.Add(Const()); if (!Is("}")) Want(","); } } }
                n = Math.Max(n, init.Count); if (n == 0) throw new BuildError(ln, $"array '{name}' needs a size");
                _globals[name] = true; _data.AppendLine($"g_{name}:"); if (init.Count > 0) _data.AppendLine(" .word " + string.Join(", ", init)); if (n > init.Count) _data.AppendLine($" .space {n - init.Count}");
            }
            else { _globals[name] = false; _data.AppendLine($"g_{name}: .word {(Eat("=") ? Const() : 0)}"); }
            if (Eat(",")) { Eat("*"); name = Name(); continue; }
            Want(";"); return;
        }
    }
    void Func(string name, int ln)
    {
        if (Builtins.ContainsKey(name)) throw new BuildError(ln, $"'{name}' is built in");
        _loc = new(); _locals = 0; _maxLoc = 0; Want("("); var ps = new List<string>();
        while (!Eat(")")) { if (Eat("void")) continue; Want("int"); Eat("*"); ps.Add(Name()); if (!Is(")")) Want(","); }
        if (!_funcs.TryAdd(name, ps.Count)) throw new BuildError(ln, $"'{name}' is already defined");
        for (int i = 0; i < ps.Count; i++) _loc[ps[i]] = (2 + ps.Count - 1 - i, false);
        L($"f_{name}"); E("push r5"); E("ldsp r5"); int at = _o.Length; Want("{"); while (!Eat("}")) Stmt();
        if (_maxLoc > 0) _o.Insert(at, $" ldsp r0\n sub r0, {_maxLoc}\n stsp r0\n");
        E("stsp r5"); E("pop r5"); E("ret");
    }

    // ---- statements ----
    int _work;
    void Deep() { if (++_work > 400000) throw new BuildError(Cur.Line, "expression too complex"); if (++_depth > 200) throw new BuildError(Cur.Line, "nested too deeply"); }
    void Stmt()
    {
        Deep(); int ln = Cur.Line; if (Cur.K == T.End) throw new BuildError(ln, "missing '}'");
        if (Eat(";")) { }
        else if (Eat("{")) { var save = _loc; _loc = new(_loc); while (!Eat("}")) Stmt(); _loc = save; }
        else if (Is("int")) { LocalDecl(); Want(";"); }
        else if (Eat("if"))
        {
            string el = New(), end = New(); Want("("); Expr(); Want(")"); E("cmp r0, 0"); E($"jz {el}"); Stmt();
            if (Eat("else")) { E($"jmp {end}"); L(el); Stmt(); L(end); } else L(el);
        }
        else if (Eat("while"))
        {
            string top = New(), end = New(); L(top); Want("("); Expr(); Want(")"); E("cmp r0, 0"); E($"jz {end}"); _loops.Push((end, top)); Stmt(); _loops.Pop(); E($"jmp {top}"); L(end);
        }
        else if (Eat("for"))
        {
            string top = New(), body = New(), step = New(), end = New(); var save = _loc; _loc = new(_loc); Want("(");
            if (Is("int")) LocalDecl(); else if (!Is(";")) Expr(); Want(";"); L(top); if (!Is(";")) { Expr(); E("cmp r0, 0"); E($"jz {end}"); }
            Want(";"); E($"jmp {body}"); L(step); if (!Is(")")) Expr(); Want(")"); E($"jmp {top}"); L(body); _loops.Push((end, step)); Stmt(); _loops.Pop(); E($"jmp {step}"); L(end); _loc = save;
        }
        else if (Eat("return")) { if (!Is(";")) Expr(); Want(";"); E("stsp r5"); E("pop r5"); E("ret"); }
        else if (Is("break") || Is("continue")) { var b = Next().S == "break"; if (_loops.Count == 0) throw new BuildError(ln, "not inside a loop"); E($"jmp {(b ? _loops.Peek().brk : _loops.Peek().cont)}"); Want(";"); }
        else { Expr(); Want(";"); }
        _depth--;
    }
    void LocalDecl()
    {
        Want("int");
        do
        {
            int ln = Cur.Line; Eat("*"); var n = Name();
            if (Eat("[")) { int c = Const(); Want("]"); if (c is < 1 or > 4096) throw new BuildError(ln, "bad array size"); _locals += c; _loc[n] = (-_locals, true); }
            else { _locals++; int off = -_locals; if (Eat("=")) { Assign(); E($"st [r5-{-off}], r0"); } _loc[n] = (off, false); }
            _maxLoc = Math.Max(_maxLoc, _locals);
        } while (Eat(","));
    }

    // ---- expressions: result in r0. An lvalue leaves its address in r0 and the caller loads it. ----
    void Expr() => Assign();
    void Assign()
    {
        Deep(); int start = _p, mark = _o.Length, lab = _label, dat = _data.Length; int calls = _calls.Count;
        if (LValue())
        {
            var op = Cur.S;
            if (Cur.K == T.Sym && op is "=" or "+=" or "-=" or "*=" or "/=" or "%=" or "&=" or "|=" or "^=" or "<<=" or ">>=")
            {
                Next(); E("push r0"); Assign();
                if (op == "=") { E("pop r1"); E("st [r1], r0"); }
                else { E("mov r1, r0"); E("pop r2"); E("ld r0, [r2]"); E("push r2"); Bin(op[..^1]); E("pop r2"); E("st [r2], r0"); }
                _depth--; return;
            }
        }
        _p = start; _o.Length = mark; _data.Length = dat; _label = lab; _calls.RemoveRange(calls, _calls.Count - calls); Binary(0); _depth--;
    }
    /// <summary>Tries to parse an assignable thing and emit its address.</summary>
    bool LValue()
    {
        if (Eat("*")) { Unary(); return true; }
        if (Cur.K != T.Id || _t[_p + 1].S == "(" || !Known(Cur.S)) return false;
        var arr = AddrOf(Next()); if (Is("[")) { Index(arr); return true; }
        return !arr;
    }
    bool Known(string n) => _loc.ContainsKey(n) || _globals.ContainsKey(n);
    bool AddrOf(Tok t)
    {
        if (_loc.TryGetValue(t.S, out var l)) { E("mov r0, r5"); E(l.off >= 0 ? $"add r0, {l.off}" : $"sub r0, {-l.off}"); return l.arr; }
        if (_globals.TryGetValue(t.S, out var g)) { E($"mov r0, g_{t.S}"); return g; }
        if (_funcs.ContainsKey(t.S)) { E($"mov r0, f_{t.S}"); return true; }
        throw new BuildError(t.Line, $"unknown name '{t.S}'");
    }
    void Index(bool arr) { Want("["); if (!arr) E("ld r0, [r0]"); E("push r0"); Expr(); Want("]"); E("pop r1"); E("add r0, r1"); }

    static readonly string[][] Prec = { new[] { "||" }, new[] { "&&" }, new[] { "|" }, new[] { "^" }, new[] { "&" }, new[] { "==", "!=" }, new[] { "<", ">", "<=", ">=" }, new[] { "<<", ">>" }, new[] { "+", "-" }, new[] { "*", "/", "%" } };
    void Binary(int lv)
    {
        if (lv == Prec.Length) { Unary(); return; }
        Binary(lv + 1);
        while (Cur.K == T.Sym && Prec[lv].Contains(Cur.S))
        {
            var op = Next().S;
            if (lv < 2) { string end = New(); E("cmp r0, 0"); Bool("jnz"); E("cmp r0, 0"); E($"{(lv == 0 ? "jnz" : "jz")} {end}"); Binary(lv + 1); E("cmp r0, 0"); Bool("jnz"); L(end); continue; }
            E("push r0"); Binary(lv + 1); E("mov r1, r0"); E("pop r0"); Bin(op);
        }
    }
    void Bool(string jump) { var t = New(); E("mov r0, 1"); E($"{jump} {t}"); E("mov r0, 0"); L(t); }
    void Bin(string op)   // r0 = r0 op r1
    {
        switch (op)
        {
            case "+": E("add r0, r1"); break; case "-": E("sub r0, r1"); break; case "*": E("mul r0, r1"); break;
            case "/": E("sdiv r0, r1"); break;
            case "%": E("mov r3, r0"); E("sdiv r0, r1"); E("mul r0, r1"); E("sub r3, r0"); E("mov r0, r3"); break;
            case "&": E("and r0, r1"); break; case "|": E("or r0, r1"); break; case "^": E("xor r0, r1"); break;
            case "<<": E("shl r0, r1"); break; case ">>": E("sar r0, r1"); break;
            default: E("cmp r0, r1"); Bool(op switch { "==" => "jz", "!=" => "jnz", "<" => "jl", ">" => "jg", "<=" => "jle", _ => "jge" }); break;
        }
    }
    void Unary()
    {
        Deep(); int ln = Cur.Line;
        if (Eat("-")) { Unary(); E("neg r0"); }
        else if (Eat("!")) { Unary(); E("cmp r0, 0"); Bool("jz"); }
        else if (Eat("~")) { Unary(); E("not r0"); }
        else if (Eat("*")) { Unary(); E("ld r0, [r0]"); }
        else if (Eat("&")) { if (Cur.K != T.Id) throw new BuildError(ln, "& needs a name"); var t = Next(); if (!Known(t.S) && !_funcs.ContainsKey(t.S)) { E($"mov r0, f_{t.S}"); } else { var a = AddrOf(t); if (Is("[")) Index(a); } }
        else if (Is("++") || Is("--")) { var op = Next().S[..1]; if (!LValue()) throw new BuildError(ln, "cannot change that"); Step(op); }
        else Primary();
        _depth--;
    }
    void Step(string op) { E("mov r2, r0"); E("ld r0, [r2]"); E(op == "+" ? "add r0, 1" : "sub r0, 1"); E("st [r2], r0"); }
    void Primary()
    {
        var t = Next();
        if (t.K == T.Num) { E($"mov r0, {t.V}"); return; }
        if (t.K == T.Str) { var l = New(); _data.AppendLine($"s_{l}: .word {string.Concat(t.S.Select(c => (int)c + ", "))}0"); E($"mov r0, s_{l}"); return; }
        if (t.K == T.Sym && t.S == "(") { Expr(); Want(")"); return; }
        if (t.K != T.Id) throw new BuildError(t.Line, $"did not expect '{t.S}' here");
        if (Eat("("))
        {
            int n = 0; var bi = Builtins.TryGetValue(t.S, out var want);
            while (!Eat(")")) { Expr(); E("push r0"); n++; if (!Is(")")) Want(","); }
            if (bi) { if (n != want) throw new BuildError(t.Line, $"{t.S}() takes {want} argument(s), not {n}"); Builtin(t.S); return; }
            _calls.Add((t.S, n, t.Line)); E($"call f_{t.S}"); if (n > 0) { E("ldsp r1"); E($"add r1, {n}"); E("stsp r1"); }
            return;
        }
        bool arr = AddrOf(t); if (Is("[")) { Index(arr); arr = false; }
        if (Is("++") || Is("--")) { if (arr) throw new BuildError(t.Line, "cannot change an array"); var op = Next().S[..1]; Step(op); E(op == "+" ? "sub r0, 1" : "add r0, 1"); return; }
        if (!arr) E("ld r0, [r0]");
    }
    void Builtin(string n)
    {
        switch (n)
        {
            case "in": E("pop r1"); E("in r0, r1"); break;
            case "out": E("pop r0"); E("pop r1"); E("out r1, r0"); break;
            case "wait": E("wait"); break; case "enable": E("ei"); break; case "disable": E("di"); break;
            case "putc": E("pop r0"); E("out 0x0000, r0"); break;
            case "print": case "printn": _used.Add(n); E("pop r0"); E($"call __{n}"); break;
            case "key": E("in r0, 0x0000"); break;
            case "background": E("pop r0"); E($"st [0x{OsHook:X}], r0"); break;
        }
    }
}
