using System.Buffers.Binary; using System.Linq.Expressions; using System.Reflection; using System.Runtime.CompilerServices; using System.Runtime.InteropServices; using System.Text; using System.Text.Json.Serialization; using ColdBlack.Sim;
namespace ColdBlack.Net;

public sealed class Writer
{
    byte[] _b = new byte[1024]; public int Length; public ReadOnlySpan<byte> Span => _b.AsSpan(0, Length); public void Clear() => Length = 0; public byte[] ToArray() => Span.ToArray();
    Span<byte> Need(int n) { if (Length + n > _b.Length) Array.Resize(ref _b, Math.Max(_b.Length * 2, Length + n)); var s = _b.AsSpan(Length, n); Length += n; return s; }
    public void Byte(byte v) => Need(1)[0] = v; public void Bool(bool v) => Byte(v ? (byte)1 : (byte)0); public void Raw(ReadOnlySpan<byte> s) => s.CopyTo(Need(s.Length));
    public void UInt(ulong v) { while (v >= 128) { Byte((byte)(v | 128)); v >>= 7; } Byte((byte)v); } public void Int(long v) => UInt((ulong)(v << 1 ^ v >> 63));
    public void Double(double v) => BinaryPrimitives.WriteDoubleLittleEndian(Need(8), v); public void Float(double v) => BinaryPrimitives.WriteSingleLittleEndian(Need(4), (float)v); public void Short(int v) => BinaryPrimitives.WriteInt16LittleEndian(Need(2), (short)v); public void ULong(ulong v) => BinaryPrimitives.WriteUInt64LittleEndian(Need(8), v);
    /// <summary>A double with the last 20 bits cleared: good to a few parts in ten billion, and noise in the rest does not count as a change.</summary>
    public void Rough(double v) => BinaryPrimitives.WriteInt64LittleEndian(Need(8), BitConverter.DoubleToInt64Bits(v) & ~0xFFFFFL);
    public void Str(string? s) { if (s == null) { UInt(0); return; } int n = Encoding.UTF8.GetByteCount(s); UInt((ulong)n + 1); Encoding.UTF8.GetBytes(s, Need(n)); }
    public void Bytes(ReadOnlySpan<byte> s) { UInt((ulong)s.Length); Raw(s); }
    public void D3(D3 v) { Double(v.X); Double(v.Y); Double(v.Z); } public void Quat(Quat q) { Double(q.X); Double(q.Y); Double(q.Z); Double(q.W); } public void Small(D3 v) { Float(v.X); Float(v.Y); Float(v.Z); }
    public void Turn(Quat q) { q = q.Norm(); Short((int)(q.X * 32767)); Short((int)(q.Y * 32767)); Short((int)(q.Z * 32767)); Short((int)(q.W * 32767)); }
}
/// <summary>Anything wrong with a message from the other side. The connection is closed; nothing is half applied on a server.</summary>
public sealed class BadMessage(string m) : Exception(m);
public ref struct Reader(ReadOnlySpan<byte> s)
{
    readonly ReadOnlySpan<byte> _s = s; public int At = 0; public readonly int Left => _s.Length - At; public readonly bool End => At >= _s.Length;
    public ReadOnlySpan<byte> Raw(int n) { if (n < 0 || n > Left) throw new BadMessage("message too short"); var r = _s.Slice(At, n); At += n; return r; }
    public byte Byte() => Raw(1)[0]; public bool Bool() => Byte() != 0; public ulong UInt() { ulong v = 0; for (int i = 0; i < 70; i += 7) { var b = Byte(); v |= (ulong)(b & 127) << i; if (b < 128) return v; } throw new BadMessage("bad number"); } public long Int() { var v = UInt(); return (long)(v >> 1) ^ -(long)(v & 1); }
    /// <summary>A count of things that each take at least one byte, so a short message cannot ask for a huge amount of memory.</summary>
    public int Count() { var n = UInt(); if (n > (ulong)Left) throw new BadMessage("bad count"); return (int)n; }
    public double Double() => BinaryPrimitives.ReadDoubleLittleEndian(Raw(8)); public double Float() => BinaryPrimitives.ReadSingleLittleEndian(Raw(4)); public int Short() => BinaryPrimitives.ReadInt16LittleEndian(Raw(2)); public ulong ULong() => BinaryPrimitives.ReadUInt64LittleEndian(Raw(8));
    public string? Str() { var n = UInt(); if (n == 0) return null; return n - 1 > (ulong)Left ? throw new BadMessage("bad text") : Encoding.UTF8.GetString(Raw((int)(n - 1))); } public string Text() => Str() ?? ""; public ReadOnlySpan<byte> Bytes() => Raw(Count());
    public D3 D3() => new(Double(), Double(), Double()); public Quat Quat() => new(Double(), Double(), Double(), Double()); public D3 Small() => new(Float(), Float(), Float());
    public Quat Turn() => new Quat(Short() / 32767.0, Short() / 32767.0, Short() / 32767.0, Short() / 32767.0).Norm();
}

/// <summary>Writes and reads the simulation's own classes, field by field, with code generated once per type. Reading fills in the object that is already there, so whatever points at it stays valid. Fields that are not saved are not sent, unless marked [Net]; [NoNet] keeps a saved one out.</summary>
public static class Codec<T>
{
    public delegate void Put(Writer w, T v); public delegate T Get(ref Reader r, T? old);
    static Put? _put; static Get? _get;
    public static void Write(Writer w, T v) => (_put ??= Make.Writer<T>())(w, v);
    public static T Read(ref Reader r, T? old = default) => (_get ??= Make.Reader<T>())(ref r, old);
}

static class Make
{
    const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static bool IsRecord(Type t) => t.GetMethod("<Clone>$", All) != null;
    /// <summary>The fields that travel, in an order both sides agree on.</summary>
    static IEnumerable<FieldInfo> Fields(Type t) => t.GetFields(All).Where(f =>
    {
        if (f.Name.EndsWith("k__BackingField")) return IsRecord(t) || t.IsValueType; if (!f.IsPublic || f.IsDefined(typeof(NoNetAttribute))) return false; return f.IsDefined(typeof(NetAttribute)) || !f.IsDefined(typeof(JsonIgnoreAttribute));
    }).OrderBy(f => f.Name, StringComparer.Ordinal);

    public static Codec<T>.Put Writer<T>()
    {
        var t = typeof(T); Codec<T>.Put P(Delegate d) => (Codec<T>.Put)d; Codec<T>.Put Of<V>(Action<Writer, V> a) => (w, v) => a(w, Unsafe.As<T, V>(ref v));
        if (t == typeof(string)) return Of<string>((w, v) => w.Str(v)); if (t == typeof(double)) return Of<double>((w, v) => w.Rough(v)); if (t == typeof(bool)) return Of<bool>((w, v) => w.Bool(v)); if (t == typeof(int)) return Of<int>((w, v) => w.Int(v)); if (t == typeof(long)) return Of<long>((w, v) => w.Int(v)); if (t == typeof(ulong)) return Of<ulong>((w, v) => w.ULong(v)); if (t == typeof(ushort)) return Of<ushort>((w, v) => w.UInt(v)); if (t == typeof(byte)) return Of<byte>((w, v) => w.Byte(v));
        if (t == typeof(D3)) return Of<D3>((w, v) => w.D3(v)); if (t == typeof(Quat)) return Of<Quat>((w, v) => w.Quat(v)); if (t == typeof(ushort[])) return Of<ushort[]>((w, v) => { w.UInt((ulong)v.Length); w.Raw(MemoryMarshal.AsBytes(v.AsSpan())); });
        if (t.IsEnum) return (w, v) => w.Int(Convert.ToInt64(v)); if (Nullable.GetUnderlyingType(t) != null) throw new NotSupportedException(t.Name);
        if (t.IsArray) return P(Generic(nameof(PutArray), t.GetElementType()!)); if (t.IsGenericType) { var g = t.GetGenericTypeDefinition(); var a = t.GetGenericArguments(); if (g == typeof(List<>)) return P(Generic(nameof(PutList), a)); if (g == typeof(HashSet<>)) return P(Generic(nameof(PutSet), a)); if (g == typeof(Dictionary<,>)) return P(Generic(nameof(PutMap), a)); }
        var w0 = Expression.Parameter(typeof(Writer)); var v0 = Expression.Parameter(t); var body = new List<Expression>(); foreach (var f in Fields(t)) body.Add(Expression.Call(typeof(Codec<>).MakeGenericType(f.FieldType), "Write", null, w0, Expression.Field(v0, f))); body.Add(Expression.Empty());
        Expression all = Expression.Block(body); if (!t.IsValueType) all = Expression.IfThenElse(Expression.ReferenceEqual(v0, Expression.Constant(null, t)), Expression.Call(w0, nameof(Net.Writer.Bool), null, Expression.Constant(false)), Expression.Block(Expression.Call(w0, nameof(Net.Writer.Bool), null, Expression.Constant(true)), all));
        return Expression.Lambda<Codec<T>.Put>(all, w0, v0).Compile();
    }
    delegate V Got<V>(ref Reader r);
    public static Codec<T>.Get Reader<T>()
    {
        var t = typeof(T); Codec<T>.Get Of<V>(Got<V> a) => (ref Reader r, T? _) => { var v = a(ref r); return Unsafe.As<V, T>(ref v); };
        if (t == typeof(string)) return Of((ref Reader r) => r.Str()); if (t == typeof(double)) return Of((ref Reader r) => r.Double()); if (t == typeof(bool)) return Of((ref Reader r) => r.Bool()); if (t == typeof(int)) return Of((ref Reader r) => (int)r.Int()); if (t == typeof(long)) return Of((ref Reader r) => r.Int()); if (t == typeof(ulong)) return Of((ref Reader r) => r.ULong()); if (t == typeof(ushort)) return Of((ref Reader r) => (ushort)r.UInt()); if (t == typeof(byte)) return Of((ref Reader r) => r.Byte());
        if (t == typeof(D3)) return Of((ref Reader r) => r.D3()); if (t == typeof(Quat)) return Of((ref Reader r) => r.Quat());
        if (t == typeof(ushort[])) return (Codec<T>.Get)(object)new Codec<ushort[]>.Get((ref Reader r, ushort[]? old) => { int n = r.Count(); var s = r.Raw(n * 2); var a = old?.Length == n ? old : new ushort[n]; s.CopyTo(MemoryMarshal.AsBytes(a.AsSpan())); return a; });
        if (t.IsEnum) return (ref Reader r, T? _) => (T)Enum.ToObject(typeof(T), r.Int());
        if (t.IsArray) return (Codec<T>.Get)Generic(nameof(GetArray), t.GetElementType()!); if (t.IsGenericType) { var g = t.GetGenericTypeDefinition(); var a = t.GetGenericArguments(); if (g == typeof(List<>)) return (Codec<T>.Get)Generic(nameof(GetList), a); if (g == typeof(HashSet<>)) return (Codec<T>.Get)Generic(nameof(GetSet), a); if (g == typeof(Dictionary<,>)) return (Codec<T>.Get)Generic(nameof(GetMap), a); }
        // records cannot be filled in place: a new one each time, made without its constructor
        var fs = Fields(t).ToArray();
        if (IsRecord(t) || t.IsValueType) { var read = fs.Select(f => typeof(Make).GetMethod(nameof(Boxed), All | BindingFlags.Static)!.MakeGenericMethod(f.FieldType).CreateDelegate<Got<object?>>()).ToArray(); return (ref Reader r, T? _) => { if (!typeof(T).IsValueType && !r.Bool()) return default!; object o = RuntimeHelpers.GetUninitializedObject(typeof(T)); for (int i = 0; i < fs.Length; i++) fs[i].SetValue(o, read[i](ref r)); return (T)o; }; }
        var rd = Expression.Parameter(typeof(Reader).MakeByRefType()); var old = Expression.Parameter(t); var o0 = Expression.Variable(t); var body = new List<Expression> { Expression.Assign(o0, Expression.Coalesce(old, Expression.New(t))) };
        foreach (var f in fs) body.Add(Expression.Assign(Expression.Field(o0, f), Expression.Call(typeof(Codec<>).MakeGenericType(f.FieldType), "Read", null, rd, Expression.Field(o0, f)))); body.Add(o0);
        return Expression.Lambda<Codec<T>.Get>(Expression.Condition(Expression.Call(rd, nameof(Net.Reader.Bool), null), Expression.Block(t, new[] { o0 }, body), Expression.Constant(null, t)), rd, old).Compile();
    }
    static object? Boxed<V>(ref Reader r) => Codec<V>.Read(ref r);
    static Delegate Generic(string name, params Type[] a) => (Delegate)typeof(Make).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)!.MakeGenericMethod(a).Invoke(null, null)!;

    static Codec<V[]>.Put PutArray<V>() => (w, v) => { w.UInt((ulong)v.Length); foreach (var x in v) Codec<V>.Write(w, x); };
    static Codec<V[]>.Get GetArray<V>() => (ref Reader r, V[]? old) => { int n = r.Count(); var a = old?.Length == n ? old : new V[n]; for (int i = 0; i < n; i++) a[i] = Codec<V>.Read(ref r, a[i]); return a; };
    static Codec<List<V>>.Put PutList<V>() => (w, v) => { w.UInt((ulong)v.Count); foreach (var x in v) Codec<V>.Write(w, x); };
    static Codec<List<V>>.Get GetList<V>() => (ref Reader r, List<V>? old) => { int n = r.Count(); var l = old ?? new(); if (l.Count > n) l.RemoveRange(n, l.Count - n); for (int i = 0; i < n; i++) if (i < l.Count) l[i] = Codec<V>.Read(ref r, l[i]); else l.Add(Codec<V>.Read(ref r)); return l; };
    static Codec<HashSet<V>>.Put PutSet<V>() => (w, v) => { w.UInt((ulong)v.Count); foreach (var x in v) Codec<V>.Write(w, x); };
    static Codec<HashSet<V>>.Get GetSet<V>() => (ref Reader r, HashSet<V>? old) => { int n = r.Count(); var s = old ?? new(); s.Clear(); for (int i = 0; i < n; i++) s.Add(Codec<V>.Read(ref r)); return s; };
    static Codec<Dictionary<K, V>>.Put PutMap<K, V>() where K : notnull => (w, v) => { w.UInt((ulong)v.Count); foreach (var (k, x) in v) { Codec<K>.Write(w, k); Codec<V>.Write(w, x); } };
    static Codec<Dictionary<K, V>>.Get GetMap<K, V>() where K : notnull => (ref Reader r, Dictionary<K, V>? old) =>
    {
        int n = r.Count(); var d = old ?? new(); if (typeof(V).IsValueType) { d.Clear(); for (int i = 0; i < n; i++) { var k = Codec<K>.Read(ref r); d[k] = Codec<V>.Read(ref r); } return d; }
        var was = new Dictionary<K, V>(d); d.Clear(); for (int i = 0; i < n; i++) { var k = Codec<K>.Read(ref r); d[k] = Codec<V>.Read(ref r, was.GetValueOrDefault(k)); } return d;
    };
}

/// <summary>The difference between two versions of the same bytes. Same length: the runs that changed. Otherwise: what both begin and end with, and the new middle.</summary>
public static class Patch
{
    public static byte[] Make(ReadOnlySpan<byte> a, ReadOnlySpan<byte> b)
    {
        var w = new Writer(); w.UInt((ulong)b.Length);
        if (a.Length == b.Length)
        {
            int at = 0, last = 0; while (at < b.Length) { int skip = a[at..].CommonPrefixLength(b[at..]); at += skip; if (at >= b.Length) break; int end = at + 1, same = 0; for (int i = end; i < b.Length && same < 4; i++) if (a[i] == b[i]) same++; else { same = 0; end = i + 1; } w.UInt((ulong)(at - last)); w.Bytes(b[at..end]); at = last = end; }
            return w.ToArray();
        }
        int pre = a.CommonPrefixLength(b), max = Math.Min(a.Length, b.Length) - pre, post = 0; while (post < max && a[a.Length - 1 - post] == b[b.Length - 1 - post]) post++; w.UInt((ulong)pre); w.UInt((ulong)post); w.Raw(b[pre..(b.Length - post)]); return w.ToArray();
    }
    public static byte[] Apply(ReadOnlySpan<byte> a, ReadOnlySpan<byte> p)
    {
        var r = new Reader(p); var len = r.UInt(); if (len > 64 << 20) throw new BadMessage("patch too large"); var b = new byte[len];
        if (a.Length == b.Length) { a.CopyTo(b); int at = 0; while (!r.End) { at += (int)r.UInt(); var s = r.Bytes(); if (at < 0 || at + s.Length > b.Length) throw new BadMessage("bad patch"); s.CopyTo(b.AsSpan(at)); at += s.Length; } return b; }
        int pre = (int)r.UInt(), post = (int)r.UInt(); if (pre < 0 || post < 0 || pre > a.Length || post > a.Length || (long)pre + post + r.Left != b.Length) throw new BadMessage("bad patch"); a[..pre].CopyTo(b); r.Raw(r.Left).CopyTo(b.AsSpan(pre)); a[(a.Length - post)..].CopyTo(b.AsSpan(b.Length - post)); return b;
    }
}
