using System.Text;
namespace ColdBlack.Sim.Computer;

public class BuildError(int line, string msg) : Exception($"line {line}: {msg}") { public int Line = line; }

public class Image
{
    public ushort[] Words = Array.Empty<ushort>();      // starts at Origin
    public int Origin;
    public Dictionary<string, int> Symbols = new();
    public Dictionary<int, int> LineOf = new();          // address -> source line
}

/// <summary>
/// Two-pass assembler. Labels "name:", comments ";", directives .org .word .ascii .asciz .space .equ.
/// Operands: r0-r7, numbers (10, 0x0A, 0b1010, 'A', -1), symbols and + - expressions, [r], [value], [r+value].
/// Bounded work: source size, output size and expression length are all capped.
/// </summary>
public static class Assembler
{
    public const int MaxSource = 256 * 1024, MaxLines = 20000;

    public static Image Build(string src, int maxWords = 65536, int origin = 0)
    {
        if (src.Length > MaxSource) throw new BuildError(0, "source too large");
        var lines = src.Replace("\r", "").Split('\n'); if (lines.Length > MaxLines) throw new BuildError(0, "too many lines");
        var sym = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var mem = new SortedDictionary<int, ushort>(); var lineOf = new Dictionary<int, int>();
        for (int pass = 0; pass < 2; pass++)
        {
            int pc = origin;
            for (int i = 0; i < lines.Length; i++)
            {
                int ln = i + 1; var s = Strip(lines[i]).Trim();
                while (true)
                {
                    int c = s.IndexOf(':'); if (c <= 0 || !IsName(s[..c])) break;
                    var name = s[..c]; if (pass == 0 && !sym.TryAdd(name, pc)) throw new BuildError(ln, $"'{name}' is defined twice");
                    s = s[(c + 1)..].Trim();
                }
                if (s.Length == 0) continue;
                int sp = s.IndexOfAny(new[] { ' ', '\t' }); var op = (sp < 0 ? s : s[..sp]).ToUpperInvariant(); var rest = sp < 0 ? "" : s[sp..].Trim();
                void Emit(int v)
                {
                    if (pc < 0 || pc >= maxWords) throw new BuildError(ln, $"program does not fit: address 0x{pc:X} past the end of memory");
                    if (pass == 1) { mem[pc] = (ushort)v; lineOf.TryAdd(pc, ln); }
                    pc++;
                }
                int Ev(string e) => Eval(e, sym, pc, ln, pass == 1);
                switch (op)
                {
                    case ".ORG": pc = Eval(rest, sym, pc, ln, true); continue;
                    case ".SPACE": { int n = Eval(rest, sym, pc, ln, true); if (n < 0 || pc + n > maxWords) throw new BuildError(ln, "space does not fit"); for (int k = 0; k < n; k++) Emit(0); continue; }
                    case ".WORD": foreach (var e in Split(rest)) Emit(Ev(e)); continue;
                    case ".EQU":
                        {
                            var p = Split(rest); if (p.Count != 2 || !IsName(p[0])) throw new BuildError(ln, ".equ name, value");
                            if (pass == 0 && !sym.TryAdd(p[0], Eval(p[1], sym, pc, ln, true))) throw new BuildError(ln, $"'{p[0]}' is defined twice"); continue;
                        }
                    case ".ASCII": case ".ASCIZ": foreach (var ch in Str(rest, ln)) Emit(ch); if (op == ".ASCIZ") Emit(0); continue;
                }
                if (op == "JB") op = "JC"; else if (op == "JAE") op = "JNC"; else if (op == "JE") op = "JZ"; else if (op == "JNE") op = "JNZ";
                if (!Enum.TryParse<Op>(op, out var o) || o == Op.Count || char.IsDigit(op[0])) throw new BuildError(ln, $"unknown instruction '{op}'");
                Encode(o, Split(rest), Emit, Ev, ln);
            }
        }
        var img = new Image { Symbols = new(sym, StringComparer.OrdinalIgnoreCase), LineOf = lineOf };
        if (mem.Count > 0)
        {
            img.Origin = mem.Keys.First(); img.Words = new ushort[mem.Keys.Last() - img.Origin + 1];
            foreach (var (a, v) in mem) img.Words[a - img.Origin] = v;
        }
        return img;
    }

    static void Encode(Op o, List<string> a, Action<int> emit, Func<string, int> ev, int ln)
    {
        int W(int rd, int rs, int m) => (int)o << 10 | rd << 7 | rs << 4 | m;
        void Need(int n) { if (a.Count != n) throw new BuildError(ln, $"{o} takes {n} operand{(n == 1 ? "" : "s")}"); }
        int Rg(string s) => Reg(s) is var r and >= 0 ? r : throw new BuildError(ln, $"expected a register, got '{s}'");
        switch (o)
        {
            case Op.NOP: case Op.HALT: case Op.WAIT: case Op.RET: case Op.IRET: case Op.EI: case Op.DI: Need(0); emit(W(0, 0, 0)); break;
            case Op.POP: case Op.NEG: case Op.NOT: case Op.LDSP: case Op.STSP: Need(1); emit(W(Rg(a[0]), 0, 0)); break;
            case Op.PUSH: case Op.INT: Need(1); if (Reg(a[0]) is var p and >= 0) emit(W(p, 0, 0)); else { emit(W(0, 0, 1)); emit(ev(a[0])); } break;
            case >= Op.JMP and <= Op.CALL: Need(1); if (Reg(a[0]) is var j and >= 0) emit(W(0, j, 0)); else { emit(W(0, 0, 1)); emit(ev(a[0])); } break;
            case Op.LD:
            case Op.ST:
                {
                    Need(2); var (mem, reg) = o == Op.LD ? (a[1], a[0]) : (a[0], a[1]); int rd = Rg(reg);
                    if (!mem.StartsWith('[') || !mem.EndsWith(']')) throw new BuildError(ln, $"{o} needs a [memory] operand");
                    var e = mem[1..^1].Trim(); int cut = e.IndexOfAny(new[] { '+', '-' }, Math.Min(1, e.Length));
                    if (Reg(e) is var b and >= 0) emit(W(rd, b, 0));
                    else if (cut > 0 && Reg(e[..cut].Trim()) is var x and >= 0) { emit(W(rd, x, 3)); emit(ev(e[cut] == '+' ? e[(cut + 1)..] : e[cut..])); }
                    else { emit(W(rd, 0, 1)); emit(ev(e)); }
                    break;
                }
            case Op.IN: case Op.OUT:
                {
                    Need(2); var (port, reg) = o == Op.IN ? (a[1], a[0]) : (a[0], a[1]); int rd = Rg(reg);
                    if (Reg(port) is var b and >= 0) emit(W(rd, b, 0)); else { emit(W(rd, 0, 1)); emit(ev(port)); }
                    break;
                }
            default: Need(2); if (Reg(a[1]) is var r and >= 0) emit(W(Rg(a[0]), r, 0)); else { emit(W(Rg(a[0]), 0, 1)); emit(ev(a[1])); } break;
        }
    }

    static int Reg(string s) => s.Length == 2 && (s[0] | 32) == 'r' && s[1] is >= '0' and <= '7' ? s[1] - '0' : -1;
    static bool IsName(string s) => s.Length > 0 && s.Length < 64 && (char.IsLetter(s[0]) || s[0] == '_') && s.All(c => char.IsLetterOrDigit(c) || c == '_');
    static string Strip(string s)
    {
        bool q = false;
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '\\' && q) { i++; continue; }
            if (s[i] == '"') q = !q;
            else if (!q && s[i] == '\'' && i + 2 < s.Length && s[i + 2] == '\'') i += 2;
            else if (s[i] == ';' && !q) return s[..i];
        }
        return s;
    }
    static List<string> Split(string s)
    {
        var r = new List<string>(); if (s.Length == 0) return r; int st = 0;
        for (int i = 0; i < s.Length; i++) { if (s[i] == '\'' && i + 2 < s.Length && s[i + 2] == '\'') { i += 2; continue; } if (s[i] == ',') { r.Add(s[st..i].Trim()); st = i + 1; } }
        r.Add(s[st..].Trim()); return r;
    }
    static string Str(string s, int ln)
    {
        s = s.Trim(); if (s.Length < 2 || s[0] != '"' || s[^1] != '"') throw new BuildError(ln, "expected a \"string\"");
        var b = new StringBuilder();
        for (int i = 1; i < s.Length - 1; i++)
        {
            if (s[i] != '\\') { b.Append(s[i]); continue; }
            b.Append(s[++i] switch { 'n' => '\n', 't' => '\t', '0' => '\0', var c => c });
        }
        return b.ToString();
    }
    static int Eval(string e, Dictionary<string, int> sym, int pc, int ln, bool strict)
    {
        e = e.Trim(); if (e.Length == 0) throw new BuildError(ln, "missing value"); if (e.Length > 400) throw new BuildError(ln, "expression too long");
        long total = 0; int i = 0, sign = 1; bool want = true;
        while (i < e.Length)
        {
            char c = e[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c is '+' or '-') { if (want) { if (c == '-') sign = -sign; } else { sign = c == '-' ? -1 : 1; want = true; } i++; continue; }
            if (!want) throw new BuildError(ln, $"cannot read '{e}'");
            long v;
            if (c == '\'' && i + 2 < e.Length && e[i + 2] == '\'') { v = e[i + 1]; i += 3; }
            else if (c == '$') { v = pc; i++; }
            else
            {
                int st = i; while (i < e.Length && (char.IsLetterOrDigit(e[i]) || e[i] == '_')) i++;
                var t = e[st..i]; if (t.Length == 0) throw new BuildError(ln, $"cannot read '{e}'");
                if (char.IsDigit(t[0])) v = Num(t, ln);
                else if (sym.TryGetValue(t, out var sv)) v = sv; else if (strict) throw new BuildError(ln, $"unknown name '{t}'"); else v = 0;
            }
            total += sign * v; sign = 1; want = false;
        }
        if (want) throw new BuildError(ln, $"cannot read '{e}'");
        if (total is < -32768 or > 65535) throw new BuildError(ln, $"{total} does not fit in 16 bits");
        return (int)total;
    }
    static long Num(string t, int ln)
    {
        try { return t.StartsWith("0x") || t.StartsWith("0X") ? Convert.ToInt32(t[2..], 16) : t.StartsWith("0b") ? Convert.ToInt32(t[2..], 2) : long.Parse(t); }
        catch { throw new BuildError(ln, $"bad number '{t}'"); }
    }

    public static (string text, int size) Disasm(Func<ushort, ushort> read, ushort at)
    {
        ushort w = read(at); int op = w >> 10, rd = w >> 7 & 7, rs = w >> 4 & 7, m = w & 15; bool imm = (m & 1) != 0; ushort v = imm ? read((ushort)(at + 1)) : (ushort)0;
        if (op >= (int)Op.Count) return ($".word 0x{w:X4}", 1);
        var o = (Op)op; string x = imm ? $"0x{v:X4}" : $"r{rs}"; string n = o.ToString().ToLowerInvariant();
        string t = o switch
        {
            Op.NOP or Op.HALT or Op.WAIT or Op.RET or Op.IRET or Op.EI or Op.DI => n,
            Op.POP or Op.NEG or Op.NOT or Op.LDSP or Op.STSP => $"{n} r{rd}",
            Op.PUSH or Op.INT => imm ? $"{n} {x}" : $"{n} r{rd}",
            >= Op.JMP and <= Op.CALL => $"{n} {x}",
            Op.LD => $"ld r{rd}, {Mem()}", Op.ST => $"st {Mem()}, r{rd}", Op.IN => $"in r{rd}, {x}", Op.OUT => $"out {x}, r{rd}",
            _ => $"{n} r{rd}, {x}"
        };
        string Mem() => m == 3 ? $"[r{rs}+0x{v:X4}]" : m == 1 ? $"[0x{v:X4}]" : $"[r{rs}]";
        return (t, imm ? 2 : 1);
    }
}
