using System.Text.Json.Serialization;
namespace ColdBlack.Sim.Computer;

public enum Op : byte
{
    NOP, HALT, WAIT, MOV, LD, ST, PUSH, POP,
    ADD, ADC, SUB, SBC, MUL, DIV, MOD, SDIV, NEG,
    AND, OR, XOR, NOT, SHL, SHR, SAR, CMP, TST,
    JMP, JZ, JNZ, JC, JNC, JN, JNN, JL, JGE, JG, JLE,
    CALL, RET, IN, OUT, INT, IRET, EI, DI, LDSP, STSP,
    Count
}

/// <summary>What the CPU sees on the other side of its bus. Address = port &lt;&lt; 8 | register.</summary>
public interface IBus
{
    ushort In(int port, int reg);
    void Out(int port, int reg, ushort value);
}

public record Tier(string Name, int Ips, int Words, int Ports)
{
    public static readonly Tier Plc = new("PLC", 1_000, 1024, 4), Basic = new("Basic", 10_000, 16384, 8),
        Standard = new("Standard", 50_000, 65536, 16), Advanced = new("Advanced", 100_000, 262144, 32), Military = new("Military", 250_000, 1048576, 64);
    public static readonly Tier[] All = { Plc, Basic, Standard, Advanced, Military };
    public static Tier Get(string n) { foreach (var t in All) if (t.Name == n) return t; throw new InvalidOperationException("no tier " + n); }
}

/// <summary>
/// The one CPU every computer in the game runs. 16-bit words, word addressed, R0-R7, PC, SP, ZCNV flags.
/// Instruction word: [15:10] opcode, [9:7] rd, [6:4] rs, [3:0] mode. Mode bit 0: a value word follows.
///   ALU/MOV/branch: mode 0 = register operand rs, mode 1 = value word.
///   LD/ST: mode 0 = [rs], 1 = [value], 3 = [rs+value].   IN/OUT: mode 0 = bus address in rs, 1 = value word.
/// Memory 0x0000-0x000F holds the 16 interrupt vectors; vector 0 is the reset address.
/// Pure interpreter: a program is only ever data, and every access is masked into this machine's own memory.
/// </summary>
public class Cpu
{
    public const int BankBase = 0xC000, BankSize = 0x4000, SysPort = 0xFF;
    [System.Text.Json.Serialization.JsonConverter(typeof(PackedWords))] public ushort[] Mem = Array.Empty<ushort>();
    public ushort[] R = new ushort[8];
    public ushort PC, SP;
    public bool Z, C, N, V, IE, Halted, Waiting, Paused;
    public ushort Pending;              // one bit per interrupt line
    public string TierName = "Basic";
    public int RomTop;                  // writes below this are ignored
    public int Bank;                    // which 16K bank shows through the window (tiers above 64K)
    public int TimerPeriodMs; public double TimerAcc, Budget;
    public long Cycles; public ulong Rnd = 0x1234;
    public string? Fault;
    [JsonIgnore] public HashSet<int> Breaks = new();
    [JsonIgnore] public IBus? Bus;
    [JsonIgnore] public Tier Tier => Tier.Get(TierName);
    [JsonIgnore] public double Clock;   // game seconds, supplied by the world

    public Cpu() { }
    public Cpu(Tier t) { TierName = t.Name; Mem = new ushort[t.Words]; }

    int Map(ushort a)
    {
        if (Mem.Length <= 65536) return a < Mem.Length ? a : -1;
        return a < BankBase ? a : (Bank + 3) * BankSize + (a - BankBase);   // bank 0 = the flat mapping
    }
    public ushort Read(ushort a) { var m = Map(a); return m < 0 || m >= Mem.Length ? (ushort)0 : Mem[m]; }
    public void Write(ushort a, ushort v) { if (a < RomTop) return; var m = Map(a); if (m >= 0 && m < Mem.Length) Mem[m] = v; }

    public void Load(ushort[] image, int at = 0)
    {
        int n = Math.Min(image.Length, Mem.Length - at); if (n > 0) Array.Copy(image, 0, Mem, at, n);
    }
    public void Reset()
    {
        Array.Clear(R); Z = C = N = V = IE = Halted = Waiting = Paused = false; Pending = 0; TimerPeriodMs = 0; TimerAcc = 0; Bank = 0; Fault = null; Budget = 0;
        SP = (ushort)Math.Min(Mem.Length - 1, BankBase - 1); PC = Read(0);
    }
    public void Raise(int irq) { Pending |= (ushort)(1 << (irq & 15)); }

    /// <summary>Advance by dt seconds of game time. Work is bounded by the tier's clock, whatever the program does.</summary>
    public void Run(double dt)
    {
        if (Mem.Length == 0 || Paused) return;
        if (TimerPeriodMs > 0)
        {
            TimerAcc += dt * 1000; if (TimerAcc >= TimerPeriodMs) { TimerAcc %= TimerPeriodMs; Raise(1); }
        }
        Budget = Math.Min(Budget + dt * Tier.Ips, Tier.Ips * 0.1 + 1);
        while (Budget >= 1)
        {
            if (Halted) { Budget = 0; return; }
            if (Waiting && Pending == 0) { Budget = 0; return; }
            Step(); Budget--;
            if (Breaks.Count > 0 && Breaks.Contains(PC)) { Paused = true; return; }
        }
    }

    public void Step()
    {
        if (Halted || Mem.Length == 0) return;
        if (Pending != 0)
        {
            Waiting = false;
            if (IE)
            {
                int n = System.Numerics.BitOperations.TrailingZeroCount(Pending); Pending &= (ushort)~(1 << n); Enter(n);
            }
        }
        if (Waiting) return;
        Cycles++;
        ushort w = Fetch(); int op = w >> 10, rd = w >> 7 & 7, rs = w >> 4 & 7, m = w & 15; bool imm = (m & 1) != 0;
        if (op >= (int)Op.Count) { Trap($"illegal opcode {w:X4} at {(ushort)(PC - 1):X4}"); return; }
        ushort val = imm ? Fetch() : R[rs];
        switch ((Op)op)
        {
            case Op.NOP: break;
            case Op.HALT: Halted = true; break;
            case Op.WAIT: Waiting = true; break;
            case Op.MOV: R[rd] = val; break;
            case Op.LD: R[rd] = Read(Addr(m, rs, val)); break;
            case Op.ST: Write(Addr(m, rs, val), R[rd]); break;
            case Op.PUSH: Push(imm ? val : R[rd]); break;
            case Op.POP: R[rd] = Pop(); break;
            case Op.ADD: Add(rd, val, 0); break;
            case Op.ADC: Add(rd, val, C ? 1 : 0); break;
            case Op.SUB: R[rd] = Sub(R[rd], val, 0); break;
            case Op.SBC: R[rd] = Sub(R[rd], val, C ? 1 : 0); break;
            case Op.CMP: Sub(R[rd], val, 0); break;
            case Op.MUL: { uint p = (uint)R[rd] * val; R[rd] = (ushort)p; C = V = p > 0xFFFF; Flags(R[rd]); break; }
            case Op.DIV: Div(rd, val, (a, b) => (ushort)(a / b)); break;
            case Op.MOD: Div(rd, val, (a, b) => (ushort)(a % b)); break;
            case Op.SDIV: Div(rd, val, (a, b) => (ushort)((short)a / (int)(short)b)); break;
            case Op.NEG: R[rd] = Sub(0, R[rd], 0); break;
            case Op.AND: Flags(R[rd] &= val); break;
            case Op.OR: Flags(R[rd] |= val); break;
            case Op.XOR: Flags(R[rd] ^= val); break;
            case Op.NOT: Flags(R[rd] = (ushort)~R[rd]); break;
            case Op.TST: Flags((ushort)(R[rd] & val)); break;
            case Op.SHL: { int s = val & 15; if (s > 0) C = (R[rd] >> (16 - s) & 1) != 0; Flags(R[rd] = (ushort)(R[rd] << s)); break; }
            case Op.SHR: { int s = val & 15; if (s > 0) C = (R[rd] >> (s - 1) & 1) != 0; Flags(R[rd] = (ushort)(R[rd] >> s)); break; }
            case Op.SAR: { int s = val & 15; if (s > 0) C = (R[rd] >> (s - 1) & 1) != 0; Flags(R[rd] = (ushort)((short)R[rd] >> s)); break; }
            case Op.JMP: PC = val; break;
            case Op.JZ: if (Z) PC = val; break;
            case Op.JNZ: if (!Z) PC = val; break;
            case Op.JC: if (C) PC = val; break;
            case Op.JNC: if (!C) PC = val; break;
            case Op.JN: if (N) PC = val; break;
            case Op.JNN: if (!N) PC = val; break;
            case Op.JL: if (N != V) PC = val; break;
            case Op.JGE: if (N == V) PC = val; break;
            case Op.JG: if (!Z && N == V) PC = val; break;
            case Op.JLE: if (Z || N != V) PC = val; break;
            case Op.CALL: Push(PC); PC = val; break;
            case Op.RET: PC = Pop(); break;
            case Op.IN: R[rd] = DoIn(val); break;
            case Op.OUT: DoOut(val, R[rd]); break;
            case Op.INT: Enter((imm ? val : R[rd]) & 15); break;
            case Op.IRET: { PC = Pop(); var f = Pop(); Z = (f & 1) != 0; C = (f & 2) != 0; N = (f & 4) != 0; V = (f & 8) != 0; IE = (f & 16) != 0; break; }
            case Op.EI: IE = true; break;
            case Op.DI: IE = false; break;
            case Op.LDSP: R[rd] = SP; break;
            case Op.STSP: SP = R[rd]; break;
        }
    }
    ushort Addr(int m, int rs, ushort val) => m switch { 3 => (ushort)(R[rs] + val), _ => val };
    ushort Fetch() { var v = Read(PC); PC++; return v; }
    void Push(ushort v) { SP--; Write(SP, v); }
    ushort Pop() { var v = Read(SP); SP++; return v; }
    void Flags(ushort v) { Z = v == 0; N = (v & 0x8000) != 0; }
    void Add(int rd, ushort b, int c)
    {
        int a = R[rd], r = a + b + c; V = (~(a ^ b) & (a ^ r) & 0x8000) != 0; C = r > 0xFFFF; R[rd] = (ushort)r; Flags(R[rd]);
    }
    ushort Sub(ushort a, ushort b, int c)
    {
        int r = a - b - c; V = ((a ^ b) & (a ^ r) & 0x8000) != 0; C = r < 0; Flags((ushort)r); return (ushort)r;
    }
    void Div(int rd, ushort b, Func<ushort, ushort, ushort> f)
    {
        if (b == 0) { V = true; R[rd] = 0xFFFF; return; }
        V = false; R[rd] = f(R[rd], b); Flags(R[rd]);
    }
    void Enter(int n)
    {
        var h = Read((ushort)n); if (h == 0 || n == 0) return;
        Push((ushort)((Z ? 1 : 0) | (C ? 2 : 0) | (N ? 4 : 0) | (V ? 8 : 0) | (IE ? 16 : 0))); Push(PC); IE = false; PC = h;
    }
    void Trap(string s) { Fault = s; Halted = true; }

    ushort DoIn(ushort a)
    {
        int port = a >> 8, reg = a & 255;
        if (port != SysPort) return port < Tier.Ports ? Bus?.In(port, reg) ?? 0 : (ushort)0;
        switch (reg)
        {
            case 0: return (ushort)TimerPeriodMs;
            case 1: return (ushort)(long)Clock;
            case 2: return (ushort)(long)(Clock * 1000 % 65536);
            case 3: Rnd = Rng.Hash(Rnd); return (ushort)Rnd;
            case 4: return (ushort)Math.Min(Mem.Length, 65535);
            case 5: return (ushort)Bank;
            case 6: return (ushort)(Tier.Ips / 1000);
            default: return 0;
        }
    }
    void DoOut(ushort a, ushort v)
    {
        int port = a >> 8, reg = a & 255;
        if (port != SysPort) { if (port < Tier.Ports) Bus?.Out(port, reg, v); return; }
        if (reg == 0) { TimerPeriodMs = v == 0 ? 0 : Math.Max((int)v, 10); TimerAcc = 0; }
        else if (reg == 5 && Mem.Length > 65536) Bank = v % (Mem.Length / BankSize - 3);
    }
}

/// <summary>Computer memory in a save: packed, as it is most of the file. Reads the plain lists of older saves as well.</summary>
sealed class PackedWords : System.Text.Json.Serialization.JsonConverter<ushort[]>
{
    const int Most = 1 << 22;
    public override ushort[] Read(ref System.Text.Json.Utf8JsonReader r, Type t, System.Text.Json.JsonSerializerOptions o)
    {
        if (r.TokenType == System.Text.Json.JsonTokenType.StartArray) { var l = new List<ushort>(); while (r.Read() && r.TokenType != System.Text.Json.JsonTokenType.EndArray) l.Add(r.GetUInt16()); return l.ToArray(); }
        var b = r.GetBytesFromBase64(); if (b.Length < 4) return Array.Empty<ushort>(); int n = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(b); if (n is < 0 or > Most) throw new System.Text.Json.JsonException("computer memory of an impossible size");
        var m = new ushort[n]; var raw = new byte[n * 2]; using var d = new System.IO.Compression.DeflateStream(new MemoryStream(b, 4, b.Length - 4), System.IO.Compression.CompressionMode.Decompress); d.ReadExactly(raw); for (int i = 0; i < n; i++) m[i] = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(raw.AsSpan(i * 2)); return m;
    }
    public override void Write(System.Text.Json.Utf8JsonWriter w, ushort[] v, System.Text.Json.JsonSerializerOptions o)
    {
        var raw = new byte[v.Length * 2]; for (int i = 0; i < v.Length; i++) System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(i * 2), v[i]); var s = new MemoryStream(); var head = new byte[4]; System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(head, v.Length); s.Write(head);
        using (var d = new System.IO.Compression.DeflateStream(s, System.IO.Compression.CompressionLevel.Fastest, true)) d.Write(raw); w.WriteBase64StringValue(s.GetBuffer().AsSpan(0, (int)s.Length));
    }
}
