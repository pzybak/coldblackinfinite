using System.Runtime.CompilerServices;
namespace ColdBlack.Sim;

/// <summary>Maths that gives the same bits on every machine. <see cref="Math"/>'s sine, logarithm, power and the like call each platform's C library,
/// and glibc, Windows and macOS round the last bit differently, so the same seed could build a slightly different world on a client than on the server.
/// These are ported from musl 1.1.19 (MIT), whose double functions come from FreeBSD's msun and Sun's fdlibm (see licences/musl-fdlibm.txt).
/// They use only IEEE basic arithmetic, square roots and bit moves, which every platform does exactly alike: no FMA, no tables beyond 2/π, no platform calls.
/// Errors are under 1 ulp, as fdlibm's. Use these in the simulation and in anything drawn from a seed; <see cref="Math.Sqrt"/>, Floor, Round, Abs, Min and Max are exact and stay.</summary>
public static partial class DMath
{
    static ulong Bits(double x) => (ulong)BitConverter.DoubleToInt64Bits(x);
    static double Dbl(ulong u) => BitConverter.Int64BitsToDouble((long)u);
    static uint Hi(double x) => (uint)(Bits(x) >> 32);
    static uint Lo(double x) => (uint)Bits(x);
    static double WithLo(double x, uint lo) => Dbl(Bits(x) & 0xffffffff00000000UL | lo);
    static double WithHi(double x, uint hi) => Dbl((ulong)hi << 32 | (Bits(x) & 0xffffffffUL));
    static double FromWords(uint hi, uint lo) => Dbl((ulong)hi << 32 | lo);

    /// <summary>x times 2^n, exactly (musl scalbn).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double ScaleB(double x, int n)
    {
        double y = x;
        if (n > 1023) { y *= 8.98846567431158e307; n -= 1023; if (n > 1023) { y *= 8.98846567431158e307; n -= 1023; if (n > 1023) n = 1023; } }
        else if (n < -1022) { y *= 2.2250738585072014e-308 * 9007199254740992.0; n += 1022 - 53; if (n < -1022) { y *= 2.2250738585072014e-308 * 9007199254740992.0; n += 1022 - 53; if (n < -1022) n = -1022; } }
        return y * Dbl((ulong)(0x3ff + n) << 52);
    }

    // ---- sine, cosine, tangent: kernels on [-π/4, π/4] and the reduction by π/2
    const double S1 = -1.66666666666666324348e-01, S2 = 8.33333333332248946124e-03, S3 = -1.98412698298579493134e-04, S4 = 2.75573137070700676789e-06, S5 = -2.50507602534068634195e-08, S6 = 1.58969099521155010221e-10;
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] static double KSin(double x, double y, bool tail)
    {
        double z = x * x, w = z * z, r = S2 + z * (S3 + z * S4) + z * w * (S5 + z * S6), v = z * x;
        return !tail ? x + v * (S1 + z * r) : x - ((z * (0.5 * y - v * r) - y) - v * S1);
    }
    const double C1 = 4.16666666666666019037e-02, C2 = -1.38888888888741095749e-03, C3 = 2.48015872894767294178e-05, C4 = -2.75573143513906633035e-07, C5 = 2.08757232129817482790e-09, C6 = -1.13596475577881948265e-11;
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] static double KCos(double x, double y)
    {
        double z = x * x, w = z * z, r = z * (C1 + z * (C2 + z * C3)) + w * w * (C4 + z * (C5 + z * C6)), hz = 0.5 * z; w = 1.0 - hz;
        return w + (((1.0 - w) - hz) + (z * r - x * y));
    }
    static readonly double[] TanT = { 3.33333333333334091986e-01, 1.33333333333201242699e-01, 5.39682539762260521377e-02, 2.18694882948595424599e-02, 8.86323982359930005737e-03, 3.59207910759131235356e-03, 1.45620945432529025516e-03, 5.88041240820264096874e-04, 2.46463134818469906812e-04, 7.81794442939557092300e-05, 7.14072491382608190305e-05, -1.85586374855275456654e-05, 2.59073051863633712884e-05 };
    const double Pio4 = 7.85398163397448278999e-01, Pio4lo = 3.06161699786838301793e-17;
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] static double KTan(double x, double y, int odd)
    {
        var T = TanT; uint hx = Hi(x); bool big = (hx & 0x7fffffff) >= 0x3FE59428, sign = false;
        if (big) { sign = hx >> 31 != 0; if (sign) { x = -x; y = -y; } x = (Pio4 - x) + (Pio4lo - y); y = 0.0; }
        double z = x * x, w = z * z;
        double r = T[1] + w * (T[3] + w * (T[5] + w * (T[7] + w * (T[9] + w * T[11]))));
        double v = z * (T[2] + w * (T[4] + w * (T[6] + w * (T[8] + w * (T[10] + w * T[12])))));
        double s = z * x; r = y + z * (s * (r + v) + y) + s * T[0]; w = x + r;
        if (big) { s = 1 - 2 * odd; v = s - 2.0 * (x + (r - w * w / (w + s))); return sign ? -v : v; }
        if (odd == 0) return w;
        double w0 = WithLo(w, 0); v = r - (w0 - x); double a = -1.0 / w, a0 = WithLo(a, 0);
        return a0 + a * (1.0 + a0 * w0 + a0 * v);
    }

    const double ToInt = 1.5 / 2.220446049250313e-16, InvPio2 = 6.36619772367581382433e-01,
        Pio2_1 = 1.57079632673412561417e+00, Pio2_1t = 6.07710050650619224932e-11, Pio2_2 = 6.07710050630396597660e-11, Pio2_2t = 2.02226624879595063154e-21, Pio2_3 = 2.02226624871116645580e-21, Pio2_3t = 8.47842766036889956997e-32;
    /// <summary>x less the nearest multiple n of π/2, as y0 + y1; returns n. For |x| over about π/4 (musl __rem_pio2).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] static int RemPio2(double x, out double y0, out double y1)
    {
        ulong u = Bits(x); bool sign = u >> 63 != 0; uint ix = (uint)(u >> 32) & 0x7fffffff; double z;
        if (ix <= 0x400f6a7a)
        {   /* |x| ~<= 5π/4 */
            if ((ix & 0xfffff) == 0x921fb) return Medium(x, ix, out y0, out y1);
            if (ix <= 0x4002d97c)
            {
                if (!sign) { z = x - Pio2_1; y0 = z - Pio2_1t; y1 = (z - y0) - Pio2_1t; return 1; }
                z = x + Pio2_1; y0 = z + Pio2_1t; y1 = (z - y0) + Pio2_1t; return -1;
            }
            if (!sign) { z = x - 2 * Pio2_1; y0 = z - 2 * Pio2_1t; y1 = (z - y0) - 2 * Pio2_1t; return 2; }
            z = x + 2 * Pio2_1; y0 = z + 2 * Pio2_1t; y1 = (z - y0) + 2 * Pio2_1t; return -2;
        }
        if (ix <= 0x401c463b)
        {   /* |x| ~<= 9π/4 */
            if (ix <= 0x4015fdbc)
            {
                if (ix == 0x4012d97c) return Medium(x, ix, out y0, out y1);
                if (!sign) { z = x - 3 * Pio2_1; y0 = z - 3 * Pio2_1t; y1 = (z - y0) - 3 * Pio2_1t; return 3; }
                z = x + 3 * Pio2_1; y0 = z + 3 * Pio2_1t; y1 = (z - y0) + 3 * Pio2_1t; return -3;
            }
            if (ix == 0x401921fb) return Medium(x, ix, out y0, out y1);
            if (!sign) { z = x - 4 * Pio2_1; y0 = z - 4 * Pio2_1t; y1 = (z - y0) - 4 * Pio2_1t; return 4; }
            z = x + 4 * Pio2_1; y0 = z + 4 * Pio2_1t; y1 = (z - y0) + 4 * Pio2_1t; return -4;
        }
        if (ix < 0x413921fb) return Medium(x, ix, out y0, out y1);
        if (ix >= 0x7ff00000) { y0 = y1 = double.NaN; return 0; }
        /* large: z = scalbn(|x|, -ilogb(x) + 23), cut into 24-bit pieces */
        z = Dbl(u & (ulong.MaxValue >> 12) | (ulong)(0x3ff + 23) << 52);
        Span<double> tx = stackalloc double[3]; int i;
        for (i = 0; i < 2; i++) { tx[i] = (int)z; z = (z - tx[i]) * 16777216.0; }
        tx[i] = z; while (tx[i] == 0.0) i--;
        int n = RemPio2Large(tx, (int)(ix >> 20) - (0x3ff + 23), i + 1, out var t0, out var t1);
        if (sign) { y0 = -t0; y1 = -t1; return -n; }
        y0 = t0; y1 = t1; return n;
    }
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] static int Medium(double x, uint ix, out double y0, out double y1)
    {
        double fn = x * InvPio2 + ToInt - ToInt; int n = (int)fn; double r = x - fn * Pio2_1, w = fn * Pio2_1t, t; y0 = r - w;
        int ey = (int)(Bits(y0) >> 52 & 0x7ff), ex = (int)(ix >> 20);
        if (ex - ey > 16)
        {
            t = r; w = fn * Pio2_2; r = t - w; w = fn * Pio2_2t - ((t - r) - w); y0 = r - w; ey = (int)(Bits(y0) >> 52 & 0x7ff);
            if (ex - ey > 49) { t = r; w = fn * Pio2_3; r = t - w; w = fn * Pio2_3t - ((t - r) - w); y0 = r - w; }
        }
        y1 = (r - y0) - w; return n;
    }

    /// <summary>2/π in 24-bit pieces, enough for any double.</summary>
    static readonly int[] IPio2 = {
        0xA2F983, 0x6E4E44, 0x1529FC, 0x2757D1, 0xF534DD, 0xC0DB62, 0x95993C, 0x439041, 0xFE5163, 0xABDEBB, 0xC561B7, 0x246E3A,
        0x424DD2, 0xE00649, 0x2EEA09, 0xD1921C, 0xFE1DEB, 0x1CB129, 0xA73EE8, 0x8235F5, 0x2EBB44, 0x84E99C, 0x7026B4, 0x5F7E41,
        0x3991D6, 0x398353, 0x39F49C, 0x845F8B, 0xBDF928, 0x3B1FF8, 0x97FFDE, 0x05980F, 0xEF2F11, 0x8B5A0A, 0x6D1F6D, 0x367ECF,
        0x27CB09, 0xB74F46, 0x3F669E, 0x5FEA2D, 0x7527BA, 0xC7EBE5, 0xF17B3D, 0x0739F7, 0x8A5292, 0xEA6BFB, 0x5FB11F, 0x8D5D08,
        0x560330, 0x46FC7B, 0x6BABF0, 0xCFBC20, 0x9AF436, 0x1DA9E3, 0x91615E, 0xE61B08, 0x659985, 0x5F14A0, 0x68408D, 0xFFD880,
        0x4D7327, 0x310606, 0x1556CA, 0x73A8C9, 0x60E27B, 0xC08C6B };
    static readonly double[] PIo2 = { 1.57079625129699707031e+00, 7.54978941586159635335e-08, 5.39030252995776476554e-15, 3.28200341580791294123e-22, 1.27065575308067607349e-29, 1.22933308981111328932e-36, 2.73370053816464559624e-44, 2.16741683877804819444e-51 };
    /// <summary>Payne–Hanek reduction for huge arguments, double precision only (musl __rem_pio2_large with prec 1).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] static int RemPio2Large(ReadOnlySpan<double> x, int e0, int nx, out double y0, out double y1)
    {
        const int jk = 4, jp = 4; Span<int> iq = stackalloc int[20]; Span<double> f = stackalloc double[20], fq = stackalloc double[20], q = stackalloc double[20];
        int jx = nx - 1, jv = (e0 - 3) / 24; if (jv < 0) jv = 0; int q0 = e0 - 24 * (jv + 1), i, j, k, n, ih, jz, carry; double z, fw;
        j = jv - jx; int m = jx + jk; for (i = 0; i <= m; i++, j++) f[i] = j < 0 ? 0.0 : IPio2[j];
        for (i = 0; i <= jk; i++) { for (j = 0, fw = 0.0; j <= jx; j++) fw += x[j] * f[jx + i - j]; q[i] = fw; }
        jz = jk;
    recompute:
        for (i = 0, j = jz, z = q[jz]; j > 0; i++, j--) { fw = (int)(5.9604644775390625E-08 * z); iq[i] = (int)(z - 16777216.0 * fw); z = q[j - 1] + fw; }
        z = ScaleB(z, q0); z -= 8.0 * Math.Floor(z * 0.125); n = (int)z; z -= n; ih = 0;
        if (q0 > 0) { i = iq[jz - 1] >> (24 - q0); n += i; iq[jz - 1] -= i << (24 - q0); ih = iq[jz - 1] >> (23 - q0); }
        else if (q0 == 0) ih = iq[jz - 1] >> 23;
        else if (z >= 0.5) ih = 2;
        if (ih > 0)
        {
            n += 1; carry = 0;
            for (i = 0; i < jz; i++) { j = iq[i]; if (carry == 0) { if (j != 0) { carry = 1; iq[i] = 0x1000000 - j; } } else iq[i] = 0xffffff - j; }
            if (q0 == 1) iq[jz - 1] &= 0x7fffff; else if (q0 == 2) iq[jz - 1] &= 0x3fffff;
            if (ih == 2) { z = 1.0 - z; if (carry != 0) z -= ScaleB(1.0, q0); }
        }
        if (z == 0.0)
        {
            j = 0; for (i = jz - 1; i >= jk; i--) j |= iq[i];
            if (j == 0)
            {
                for (k = 1; iq[jk - k] == 0; k++) { }
                for (i = jz + 1; i <= jz + k; i++) { f[jx + i] = IPio2[jv + i]; for (j = 0, fw = 0.0; j <= jx; j++) fw += x[j] * f[jx + i - j]; q[i] = fw; }
                jz += k; goto recompute;
            }
        }
        if (z == 0.0) { jz -= 1; q0 -= 24; while (iq[jz] == 0) { jz--; q0 -= 24; } }
        else
        {
            z = ScaleB(z, -q0);
            if (z >= 16777216.0) { fw = (int)(5.9604644775390625E-08 * z); iq[jz] = (int)(z - 16777216.0 * fw); jz += 1; q0 += 24; iq[jz] = (int)fw; }
            else iq[jz] = (int)z;
        }
        fw = ScaleB(1.0, q0); for (i = jz; i >= 0; i--) { q[i] = fw * iq[i]; fw *= 5.9604644775390625E-08; }
        for (i = jz; i >= 0; i--) { for (fw = 0.0, k = 0; k <= jp && k <= jz - i; k++) fw += PIo2[k] * q[i + k]; fq[jz - i] = fw; }
        fw = 0.0; for (i = jz; i >= 0; i--) fw += fq[i];
        y0 = ih == 0 ? fw : -fw; fw = fq[0] - fw; for (i = 1; i <= jz; i++) fw += fq[i];
        y1 = ih == 0 ? fw : -fw; return n & 7;
    }

    /// <summary>Sine (musl sin).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double Sin(double x)
    {
        uint ix = Hi(x) & 0x7fffffff;
        if (ix <= 0x3fe921fb) return ix < 0x3e500000 ? x : KSin(x, 0.0, false);
        if (ix >= 0x7ff00000) return double.NaN;
        int n = RemPio2(x, out var y0, out var y1);
        return (n & 3) switch { 0 => KSin(y0, y1, true), 1 => KCos(y0, y1), 2 => -KSin(y0, y1, true), _ => -KCos(y0, y1) };
    }
    /// <summary>Cosine (musl cos).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double Cos(double x)
    {
        uint ix = Hi(x) & 0x7fffffff;
        if (ix <= 0x3fe921fb) return ix < 0x3e46a09e ? 1.0 : KCos(x, 0);
        if (ix >= 0x7ff00000) return double.NaN;
        int n = RemPio2(x, out var y0, out var y1);
        return (n & 3) switch { 0 => KCos(y0, y1), 1 => -KSin(y0, y1, true), 2 => -KCos(y0, y1), _ => KSin(y0, y1, true) };
    }
    /// <summary>Sine and cosine with one reduction: the same bits as <see cref="Sin"/> and <see cref="Cos"/>, a little faster.</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static (double Sin, double Cos) SinCos(double x)
    {
        uint ix = Hi(x) & 0x7fffffff;
        if (ix <= 0x3fe921fb) return (ix < 0x3e500000 ? x : KSin(x, 0.0, false), ix < 0x3e46a09e ? 1.0 : KCos(x, 0));
        if (ix >= 0x7ff00000) return (double.NaN, double.NaN);
        int n = RemPio2(x, out var y0, out var y1); double s = KSin(y0, y1, true), c = KCos(y0, y1);
        return (n & 3) switch { 0 => (s, c), 1 => (c, -s), 2 => (-s, -c), _ => (-c, s) };
    }
    /// <summary>Tangent (musl tan).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double Tan(double x)
    {
        uint ix = Hi(x) & 0x7fffffff;
        if (ix <= 0x3fe921fb) return ix < 0x3e400000 ? x : KTan(x, 0.0, 0);
        if (ix >= 0x7ff00000) return double.NaN;
        int n = RemPio2(x, out var y0, out var y1); return KTan(y0, y1, n & 1);
    }

    // ---- inverse sine, cosine and tangent
    const double Pio2Hi = 1.57079632679489655800e+00, Pio2Lo = 6.12323399573676603587e-17,
        PS0 = 1.66666666666666657415e-01, PS1 = -3.25565818622400915405e-01, PS2 = 2.01212532134862925881e-01, PS3 = -4.00555345006794114027e-02, PS4 = 7.91534994289814532176e-04, PS5 = 3.47933107596021167570e-05,
        QS1 = -2.40339491173441421878e+00, QS2 = 2.02094576023350569471e+00, QS3 = -6.88283971605453293030e-01, QS4 = 7.70381505559019352791e-02;
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] static double R(double z) { double p = z * (PS0 + z * (PS1 + z * (PS2 + z * (PS3 + z * (PS4 + z * PS5))))), q = 1.0 + z * (QS1 + z * (QS2 + z * (QS3 + z * QS4))); return p / q; }
    /// <summary>Arc sine (musl asin).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double Asin(double x)
    {
        uint hx = Hi(x), ix = hx & 0x7fffffff;
        if (ix >= 0x3ff00000) return ((ix - 0x3ff00000) | Lo(x)) == 0 ? x * Pio2Hi : double.NaN;
        if (ix < 0x3fe00000) return ix < 0x3e500000 && ix >= 0x00100000 ? x : x + x * R(x * x);
        double z = (1 - Math.Abs(x)) * 0.5, s = Math.Sqrt(z), r = R(z);
        if (ix >= 0x3fef3333) x = Pio2Hi - (2 * (s + s * r) - Pio2Lo);
        else { double f = WithLo(s, 0), c = (z - f * f) / (s + f); x = 0.5 * Pio2Hi - (2 * s * r - (Pio2Lo - 2 * c) - (0.5 * Pio2Hi - 2 * f)); }
        return hx >> 31 != 0 ? -x : x;
    }
    /// <summary>Arc cosine (musl acos).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double Acos(double x)
    {
        uint hx = Hi(x), ix = hx & 0x7fffffff;
        if (ix >= 0x3ff00000) { if (((ix - 0x3ff00000) | Lo(x)) == 0) return hx >> 31 != 0 ? 2 * Pio2Hi : 0; return double.NaN; }
        if (ix < 0x3fe00000) return ix <= 0x3c600000 ? Pio2Hi : Pio2Hi - (x - (Pio2Lo - x * R(x * x)));
        double z, s, w;
        if (hx >> 31 != 0) { z = (1.0 + x) * 0.5; s = Math.Sqrt(z); w = R(z) * s - Pio2Lo; return 2 * (Pio2Hi - (s + w)); }
        z = (1.0 - x) * 0.5; s = Math.Sqrt(z); double df = WithLo(s, 0), c = (z - df * df) / (s + df); w = R(z) * s + c; return 2 * (df + w);
    }
    static readonly double[] AtanHi = { 4.63647609000806093515e-01, 7.85398163397448278999e-01, 9.82793723247329054082e-01, 1.57079632679489655800e+00 };
    static readonly double[] AtanLo = { 2.26987774529616870924e-17, 3.06161699786838301793e-17, 1.39033110312309984516e-17, 6.12323399573676603587e-17 };
    static readonly double[] AT = { 3.33333333333329318027e-01, -1.99999999998764832476e-01, 1.42857142725034663711e-01, -1.11111104054623557880e-01, 9.09088713343650656196e-02, -7.69187620504482999495e-02, 6.66107313738753120669e-02, -5.83357013379057348645e-02, 4.97687799461593236017e-02, -3.65315727442169155270e-02, 1.62858201153657823623e-02 };
    /// <summary>Arc tangent (musl atan).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double Atan(double x)
    {
        uint ix = Hi(x); bool sign = ix >> 31 != 0; ix &= 0x7fffffff; int id; double z;
        if (ix >= 0x44100000) { if (double.IsNaN(x)) return x; z = AtanHi[3]; return sign ? -z : z; }
        if (ix < 0x3fdc0000) { if (ix < 0x3e400000) return x; id = -1; }
        else
        {
            x = Math.Abs(x);
            if (ix < 0x3ff30000) { if (ix < 0x3fe60000) { id = 0; x = (2.0 * x - 1.0) / (2.0 + x); } else { id = 1; x = (x - 1.0) / (x + 1.0); } }
            else if (ix < 0x40038000) { id = 2; x = (x - 1.5) / (1.0 + 1.5 * x); }
            else { id = 3; x = -1.0 / x; }
        }
        var a = AT; z = x * x; double w = z * z;
        double s1 = z * (a[0] + w * (a[2] + w * (a[4] + w * (a[6] + w * (a[8] + w * a[10]))))), s2 = w * (a[1] + w * (a[3] + w * (a[5] + w * (a[7] + w * a[9]))));
        if (id < 0) return x - x * (s1 + s2);
        z = AtanHi[id] - (x * (s1 + s2) - AtanLo[id] - x); return sign ? -z : z;
    }
    const double Pi = 3.1415926535897931160E+00, PiLo = 1.2246467991473531772E-16;
    /// <summary>The angle of (x, y) from the x axis, in (-π, π] (musl atan2).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double Atan2(double y, double x)
    {
        if (double.IsNaN(x) || double.IsNaN(y)) return double.NaN;
        uint ix = Hi(x), lx = Lo(x), iy = Hi(y), ly = Lo(y);
        if (((ix - 0x3ff00000) | lx) == 0) return Atan(y);
        uint m = ((iy >> 31) & 1) | ((ix >> 30) & 2); ix &= 0x7fffffff; iy &= 0x7fffffff;
        if ((iy | ly) == 0) return m switch { 0 or 1 => y, 2 => Pi, _ => -Pi };
        if ((ix | lx) == 0) return (m & 1) != 0 ? -Pi / 2 : Pi / 2;
        if (ix == 0x7ff00000)
        {
            if (iy == 0x7ff00000) return m switch { 0 => Pi / 4, 1 => -Pi / 4, 2 => 3 * Pi / 4, _ => -3 * Pi / 4 };
            return m switch { 0 => 0.0, 1 => -0.0, 2 => Pi, _ => -Pi };
        }
        if (ix + (64 << 20) < iy || iy == 0x7ff00000) return (m & 1) != 0 ? -Pi / 2 : Pi / 2;
        double z = (m & 2) != 0 && iy + (64 << 20) < ix ? 0 : Atan(Math.Abs(y / x));
        return m switch { 0 => z, 1 => -z, 2 => Pi - (z - PiLo), _ => (z - PiLo) - Pi };
    }
}
