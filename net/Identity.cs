using System.Buffers.Binary; using System.IO.Compression; using System.Security.Cryptography; using System.Text;
namespace ColdBlack.Net;

/// <summary>Who somebody is: a key pair made on their own machine the first time they play. Servers know players by the public half, so nobody needs an account and a name cannot be taken over. Servers have one too, so a client notices if another machine answers at the same address.</summary>
public sealed class Identity : IDisposable
{
    readonly ECDsa _k; public byte[] Public { get; } public string Id { get; }
    Identity(ECDsa k) { _k = k; Public = k.ExportSubjectPublicKeyInfo(); Id = Name(Public); }
    public static string Name(ReadOnlySpan<byte> pub) => Convert.ToHexString(SHA256.HashData(pub))[..32].ToLowerInvariant();
    public static Identity New() => new(ECDsa.Create(ECCurve.NamedCurves.nistP256));
    /// <summary>Reads the key, or makes one. The file is only readable by its owner; whoever has it is that player.</summary>
    public static Identity Load(string path)
    {
        if (File.Exists(path)) { var k = ECDsa.Create(); k.ImportFromPem(File.ReadAllText(path)); return new(k); }
        var n = New(); if (Path.GetDirectoryName(path) is { Length: > 0 } dir) Directory.CreateDirectory(dir); var o = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write }; if (!OperatingSystem.IsWindows()) o.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        using var f = new StreamWriter(path, o); f.Write(n._k.ExportPkcs8PrivateKeyPem()); return n;
    }
    public byte[] Sign(string what, params byte[][] parts) => _k.SignData(Pack(what, parts), HashAlgorithmName.SHA256);
    public static bool Check(byte[] pub, byte[] sig, string what, params byte[][] parts) { try { using var k = ECDsa.Create(); k.ImportSubjectPublicKeyInfo(pub, out _); return k.KeySize == 256 && k.VerifyData(Pack(what, parts), sig, HashAlgorithmName.SHA256); } catch (CryptographicException) { return false; } }
    static byte[] Pack(string what, byte[][] parts) { var w = new Writer(); w.Str(what); foreach (var p in parts) w.Bytes(p); return w.ToArray(); }
    public void Dispose() => _k.Dispose();
}

/// <summary>The sealed pipe between a client and a server. Both make a key for this one connection, so a recording of it is worthless later. Every message is encrypted, cannot be altered, and is only accepted once.</summary>
public sealed class Seal : IDisposable
{
    readonly AesGcm _out, _in; readonly ulong[] _sent = new ulong[2], _seen = new ulong[2];
    Seal(byte[] o, byte[] i) { _out = new(o, 16); _in = new(i, 16); }
    public static (ECDiffieHellman key, byte[] pub) Half() { var k = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256); return (k, k.ExportSubjectPublicKeyInfo()); }
    public static Seal Join(ECDiffieHellman mine, byte[] theirs, byte[] clientPub, byte[] serverPub, bool server)
    {
        byte[] secret; try { using var o = ECDiffieHellman.Create(); o.ImportSubjectPublicKeyInfo(theirs, out _); if (o.KeySize != 256) throw new BadMessage("bad key"); secret = mine.DeriveRawSecretAgreement(o.PublicKey); } catch (CryptographicException) { throw new BadMessage("bad key"); }
        var keys = HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, 64, clientPub.Concat(serverPub).ToArray(), Encoding.UTF8.GetBytes("coldblackinfinite session")); var a = keys[..32]; var b = keys[32..]; return server ? new(b, a) : new(a, b);
    }
    /// <summary>lane 0 is the reliable one, lane 1 the one that may lose messages. Each counts separately.</summary>
    public byte[] Close(ReadOnlySpan<byte> m, int lane)
    {
        bool pack = m.Length > 400 && lane == 0; byte[]? small = null; if (pack) { using var ms = new MemoryStream(); using (var z = new BrotliStream(ms, CompressionLevel.Fastest, true)) z.Write(m); small = ms.ToArray(); if (small.Length >= m.Length) { small = null; pack = false; } } if (small != null) m = small;
        var r = new byte[9 + m.Length + 16]; r[0] = (byte)(lane | (pack ? 2 : 0)); BinaryPrimitives.WriteUInt64LittleEndian(r.AsSpan(1), ++_sent[lane]); Span<byte> n = stackalloc byte[12]; r.AsSpan(0, 9).CopyTo(n); _out.Encrypt(n, m, r.AsSpan(9, m.Length), r.AsSpan(9 + m.Length)); return r;
    }
    /// <summary>Null if it is not genuine or has been seen before.</summary>
    public byte[]? Open(ReadOnlySpan<byte> r, int lane, int most)
    {
        if (r.Length < 25 || (r[0] & 1) != lane || r[0] > 3 || r.Length > most) return null; ulong c = BinaryPrimitives.ReadUInt64LittleEndian(r[1..]); if (c <= _seen[lane]) return null; Span<byte> n = stackalloc byte[12]; r[..9].CopyTo(n); var m = new byte[r.Length - 25];
        try { _in.Decrypt(n, r[9..^16], r[^16..], m); } catch (CryptographicException) { return null; } _seen[lane] = c; if ((r[0] & 2) == 0) return m;
        using var z = new BrotliStream(new MemoryStream(m), CompressionMode.Decompress); using var o = new MemoryStream(); var buf = new byte[16384]; int k; try { while ((k = z.Read(buf)) > 0) { if (o.Length + k > most) return null; o.Write(buf, 0, k); } } catch (InvalidDataException) { return null; } return o.ToArray();
    }
    public void Dispose() { _out.Dispose(); _in.Dispose(); }
}
