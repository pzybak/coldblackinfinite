using System.Runtime.CompilerServices;
namespace ColdBlack.Sim;

/// <summary>The exponential side of <see cref="DMath"/>: e^x, logarithms, powers, cube roots and tanh, ported from musl 1.1.19 (fdlibm). See licences/musl-fdlibm.txt.</summary>
public static partial class DMath
{
    const double Ln2Hi = 6.93147180369123816490e-01, Ln2Lo = 1.90821492927058770002e-10, InvLn2 = 1.44269504088896338700e+00,
        P1 = 1.66666666666666019037e-01, P2 = -2.77777777770155933842e-03, P3 = 6.61375632143793436117e-05, P4 = -1.65339022054652515390e-06, P5 = 4.13813679705723846039e-08;
    /// <summary>e to the x (musl exp, fdlibm).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double Exp(double x)
    {
        uint hx = Hi(x); int sign = (int)(hx >> 31), k; hx &= 0x7fffffff; double hi, lo;
        if (hx >= 0x4086232b)
        {   /* |x| >= 708.39 */
            if (double.IsNaN(x)) return x;
            if (x > 709.782712893383973096) return double.PositiveInfinity;
            if (x < -708.39641853226410622 && x < -745.13321910194110842) return 0;
        }
        if (hx > 0x3fd62e42)
        {   /* |x| > 0.5 ln2 */
            k = hx >= 0x3ff0a2b2 ? (int)(InvLn2 * x + (sign != 0 ? -0.5 : 0.5)) : 1 - sign - sign;
            hi = x - k * Ln2Hi; lo = k * Ln2Lo; x = hi - lo;
        }
        else if (hx > 0x3e300000) { k = 0; hi = x; lo = 0; }
        else return 1 + x;
        double xx = x * x, c = x - xx * (P1 + xx * (P2 + xx * (P3 + xx * (P4 + xx * P5)))), y = 1 + (x * c / (2 - c) - lo + hi);
        return k == 0 ? y : ScaleB(y, k);
    }

    const double Lg1 = 6.666666666666735130e-01, Lg2 = 3.999999999940941908e-01, Lg3 = 2.857142874366239149e-01, Lg4 = 2.222219843214978396e-01, Lg5 = 1.818357216161805012e-01, Lg6 = 1.531383769920937332e-01, Lg7 = 1.479819860511658591e-01;
    /// <summary>Splits x into k and f with x = 2^k (1 + f), 1 + f in [√2/2, √2]; false with the answer in <paramref name="special"/> for zero, negatives, infinity, NaN and one.</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] static bool LogSplit(double x, out int k, out double f, out double special)
    {
        ulong u = Bits(x); uint hx = (uint)(u >> 32); k = 0; f = 0; special = 0;
        if (hx < 0x00100000 || hx >> 31 != 0)
        {
            if (u << 1 == 0) { special = double.NegativeInfinity; return false; }
            if (hx >> 31 != 0) { special = double.NaN; return false; }
            k -= 54; x *= 18014398509481984.0; u = Bits(x); hx = (uint)(u >> 32);
        }
        else if (hx >= 0x7ff00000) { special = x; return false; }
        else if (hx == 0x3ff00000 && u << 32 == 0) { special = 0; return false; }
        hx += 0x3ff00000 - 0x3fe6a09e; k += (int)(hx >> 20) - 0x3ff; hx = (hx & 0x000fffff) + 0x3fe6a09e;
        f = Dbl((ulong)hx << 32 | (u & 0xffffffff)) - 1.0; return true;
    }
    /// <summary>Natural logarithm (musl log, fdlibm).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double Log(double x)
    {
        if (!LogSplit(x, out int k, out double f, out double sp)) return sp;
        double hfsq = 0.5 * f * f, s = f / (2.0 + f), z = s * s, w = z * z, t1 = w * (Lg2 + w * (Lg4 + w * Lg6)), t2 = z * (Lg1 + w * (Lg3 + w * (Lg5 + w * Lg7))), R = t2 + t1, dk = k;
        return s * (hfsq + R) + dk * Ln2Lo - hfsq + f + dk * Ln2Hi;
    }
    const double IvLn10Hi = 4.34294481878168880939e-01, IvLn10Lo = 2.50829467116452752298e-11, Log10_2Hi = 3.01029995663611771306e-01, Log10_2Lo = 3.69423907715893078616e-13;
    /// <summary>Base-ten logarithm (musl log10, fdlibm).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double Log10(double x)
    {
        if (!LogSplit(x, out int k, out double f, out double sp)) return sp;
        double hfsq = 0.5 * f * f, s = f / (2.0 + f), z = s * s, w = z * z, t1 = w * (Lg2 + w * (Lg4 + w * Lg6)), t2 = z * (Lg1 + w * (Lg3 + w * (Lg5 + w * Lg7))), R = t2 + t1;
        double hi = Dbl(Bits(f - hfsq) & 0xffffffff00000000UL), lo = f - hi - hfsq + s * (hfsq + R), valHi = hi * IvLn10Hi, dk = k, y = dk * Log10_2Hi, valLo = dk * Log10_2Lo + (lo + hi) * IvLn10Lo + lo * IvLn10Hi;
        w = y + valHi; valLo += (y - w) + valHi; valHi = w; return valLo + valHi;
    }

    const double Two53 = 9007199254740992.0, Huge = 1.0e300, Tiny = 1.0e-300,
        L1 = 5.99999999999994648725e-01, L2 = 4.28571428578550184252e-01, L3 = 3.33333329818377432918e-01, L4 = 2.72728123808534006489e-01, L5 = 2.30660745775561754067e-01, L6 = 2.06975017800338417784e-01,
        Lg2_ = 6.93147180559945286227e-01, Lg2H = 6.93147182464599609375e-01, Lg2L = -1.90465429995776804525e-09, Ovt = 8.0085662595372944372e-017,
        Cp = 9.61796693925975554329e-01, CpH = 9.61796700954437255859e-01, CpL = -7.02846165095275826516e-09, IvLn2 = 1.44269504088896338700e+00, IvLn2H = 1.44269502162933349609e+00, IvLn2L = 1.92596299112661746887e-08;
    static readonly double[] Bp = { 1.0, 1.5 }, DpH = { 0.0, 5.84962487220764160156e-01 }, DpL = { 0.0, 1.35003920212974897128e-08 };
    /// <summary>x to the power y (musl pow, fdlibm).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double Pow(double x, double y)
    {
        int hx = (int)Hi(x), hy = (int)Hi(y); uint lx = Lo(x), ly = Lo(y); int ix = hx & 0x7fffffff, iy = hy & 0x7fffffff, i, j, k, n, yisint = 0;
        double z, ax, zH, zL, pH, pL, y1, t1, t2, r, s, t, u, v, w;
        if ((iy | ly) == 0) return 1.0;
        if (hx == 0x3ff00000 && lx == 0) return 1.0;
        if (ix > 0x7ff00000 || (ix == 0x7ff00000 && lx != 0) || iy > 0x7ff00000 || (iy == 0x7ff00000 && ly != 0)) return double.NaN;
        if (hx < 0)
        {
            if (iy >= 0x43400000) yisint = 2;
            else if (iy >= 0x3ff00000)
            {
                k = (iy >> 20) - 0x3ff;
                if (k > 20) { uint jj = ly >> (52 - k); if (jj << (52 - k) == ly) yisint = 2 - (int)(jj & 1); }
                else if (ly == 0) { uint jj = (uint)iy >> (20 - k); if (jj << (20 - k) == (uint)iy) yisint = 2 - (int)(jj & 1); }
            }
        }
        if (ly == 0)
        {
            if (iy == 0x7ff00000)
            {
                if ((((uint)ix - 0x3ff00000u) | lx) == 0) return 1.0;
                if (ix >= 0x3ff00000) return hy >= 0 ? y : 0.0;
                return hy >= 0 ? 0.0 : -y;
            }
            if (iy == 0x3ff00000) return hy >= 0 ? x : 1 / x;
            if (hy == 0x40000000) return x * x;
            if (hy == 0x3fe00000 && hx >= 0) return Math.Sqrt(x);
        }
        ax = Math.Abs(x);
        if (lx == 0 && (ix == 0x7ff00000 || ix == 0 || ix == 0x3ff00000))
        {
            z = ax; if (hy < 0) z = 1.0 / z;
            if (hx < 0) { if (((ix - 0x3ff00000) | yisint) == 0) z = double.NaN; else if (yisint == 1) z = -z; }
            return z;
        }
        s = 1.0;
        if (hx < 0) { if (yisint == 0) return double.NaN; if (yisint == 1) s = -1.0; }
        if (iy > 0x41e00000)
        {   /* |y| > 2^31 */
            if (iy > 0x43f00000) { if (ix <= 0x3fefffff) return hy < 0 ? Huge * Huge : Tiny * Tiny; if (ix >= 0x3ff00000) return hy > 0 ? Huge * Huge : Tiny * Tiny; }
            if (ix < 0x3fefffff) return hy < 0 ? s * Huge * Huge : s * Tiny * Tiny;
            if (ix > 0x3ff00000) return hy > 0 ? s * Huge * Huge : s * Tiny * Tiny;
            t = ax - 1.0; w = (t * t) * (0.5 - t * (0.3333333333333333333333 - t * 0.25)); u = IvLn2H * t; v = t * IvLn2L - w * IvLn2;
            t1 = WithLo(u + v, 0); t2 = v - (t1 - u);
        }
        else
        {
            n = 0;
            if (ix < 0x00100000) { ax *= Two53; n -= 53; ix = (int)Hi(ax); }
            n += (ix >> 20) - 0x3ff; j = ix & 0x000fffff; ix = j | 0x3ff00000;
            if (j <= 0x3988E) k = 0; else if (j < 0xBB67A) k = 1; else { k = 0; n += 1; ix -= 0x00100000; }
            ax = WithHi(ax, (uint)ix);
            u = ax - Bp[k]; v = 1.0 / (ax + Bp[k]); double ss = u * v, sH = WithLo(ss, 0);
            double tH = FromWords((uint)(((ix >> 1) | 0x20000000) + 0x00080000 + (k << 18)), 0), tL = ax - (tH - Bp[k]), sL = v * ((u - sH * tH) - sH * tL);
            double s2 = ss * ss; r = s2 * s2 * (L1 + s2 * (L2 + s2 * (L3 + s2 * (L4 + s2 * (L5 + s2 * L6))))); r += sL * (sH + ss);
            s2 = sH * sH; tH = WithLo(3.0 + s2 + r, 0); tL = r - ((tH - 3.0) - s2);
            u = sH * tH; v = sL * tH + tL * ss;
            pH = WithLo(u + v, 0); pL = v - (pH - u); zH = CpH * pH; zL = CpL * pH + pL * Cp + DpL[k];
            t = n; t1 = WithLo(((zH + zL) + DpH[k]) + t, 0); t2 = zL - (((t1 - t) - DpH[k]) - zH);
        }
        y1 = WithLo(y, 0); pL = (y - y1) * t1 + y * t2; pH = y1 * t1; z = pL + pH;
        j = (int)Hi(z); i = (int)Lo(z);
        if (j >= 0x40900000) { if (((j - 0x40900000) | i) != 0) return s * Huge * Huge; if (pL + Ovt > z - pH) return s * Huge * Huge; }
        else if ((j & 0x7fffffff) >= 0x4090cc00) { if ((((uint)j - 0xc090cc00u) | (uint)i) != 0) return s * Tiny * Tiny; if (pL <= z - pH) return s * Tiny * Tiny; }
        i = j & 0x7fffffff; k = (i >> 20) - 0x3ff; n = 0;
        if (i > 0x3fe00000)
        {
            n = j + (0x00100000 >> (k + 1)); k = ((n & 0x7fffffff) >> 20) - 0x3ff;
            t = FromWords((uint)(n & ~(0x000fffff >> k)), 0); n = ((n & 0x000fffff) | 0x00100000) >> (20 - k); if (j < 0) n = -n; pH -= t;
        }
        t = WithLo(pL + pH, 0); u = t * Lg2H; v = (pL - (t - pH)) * Lg2_ + t * Lg2L; z = u + v; w = v - (z - u);
        t = z * z; t1 = z - t * (P1 + t * (P2 + t * (P3 + t * (P4 + t * P5)))); r = (z * t1) / (t1 - 2.0) - (w + z * w); z = 1.0 - (r - z);
        j = (int)Hi(z); j += n << 20;
        z = (j >> 20) <= 0 ? ScaleB(z, n) : WithHi(z, (uint)j);
        return s * z;
    }

    const uint B1 = 715094163, B2 = 696219795;
    const double CP0 = 1.87595182427177009643, CP1 = -1.88497979543377169875, CP2 = 1.621429720105354466140, CP3 = -0.758397934778766047437, CP4 = 0.145996192886612446982;
    /// <summary>Cube root (musl cbrt).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double Cbrt(double x)
    {
        ulong u = Bits(x); uint hx = (uint)(u >> 32) & 0x7fffffff;
        if (hx >= 0x7ff00000) return x + x;
        if (hx < 0x00100000) { u = Bits(x * 18014398509481984.0); hx = (uint)(u >> 32) & 0x7fffffff; if (hx == 0) return x; hx = hx / 3 + B2; }
        else hx = hx / 3 + B1;
        u &= 1UL << 63; u |= (ulong)hx << 32; double t = Dbl(u);
        double r = (t * t) * (t / x); t = t * ((CP0 + r * (CP1 + r * CP2)) + ((r * r) * r) * (CP3 + r * CP4));
        t = Dbl((Bits(t) + 0x80000000UL) & 0xffffffffc0000000UL);
        double s = t * t; r = x / s; double w = t + t; r = (r - t) / (w + r); return t + t * r;
    }

    const double OThreshold = 7.09782712893383973096e+02, Q1 = -3.33333333333331316428e-02, Q2 = 1.58730158725481460165e-03, Q3 = -7.93650757867487942473e-05, Q4 = 4.00821782732936239552e-06, Q5 = -2.01099218183624371326e-07;
    /// <summary>e^x - 1, accurate near zero (musl expm1).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double Expm1(double x)
    {
        ulong u = Bits(x); uint hx = (uint)(u >> 32) & 0x7fffffff; bool sign = u >> 63 != 0; int k; double hi, lo, c = 0, t, y;
        if (hx >= 0x4043687A) { if (double.IsNaN(x)) return x; if (sign) return -1; if (x > OThreshold) return double.PositiveInfinity; }
        if (hx > 0x3fd62e42)
        {
            if (hx < 0x3FF0A2B2) { if (!sign) { hi = x - Ln2Hi; lo = Ln2Lo; k = 1; } else { hi = x + Ln2Hi; lo = -Ln2Lo; k = -1; } }
            else { k = (int)(InvLn2 * x + (sign ? -0.5 : 0.5)); t = k; hi = x - t * Ln2Hi; lo = t * Ln2Lo; }
            x = hi - lo; c = (hi - x) - lo;
        }
        else if (hx < 0x3c900000) return x;
        else k = 0;
        double hfx = 0.5 * x, hxs = x * hfx, r1 = 1.0 + hxs * (Q1 + hxs * (Q2 + hxs * (Q3 + hxs * (Q4 + hxs * Q5)))); t = 3.0 - r1 * hfx; double e = hxs * ((r1 - t) / (6.0 - x * t));
        if (k == 0) return x - (x * e - hxs);
        e = x * (e - c) - c; e -= hxs;
        if (k == -1) return 0.5 * (x - e) - 0.5;
        if (k == 1) return x < -0.25 ? -2.0 * (e - (x + 0.5)) : 1.0 + 2.0 * (x - e);
        double twopk = Dbl((ulong)(0x3ff + k) << 52);
        if (k < 0 || k > 56) { y = x - e + 1.0; y = k == 1024 ? y * 2.0 * 8.98846567431158e307 : y * twopk; return y - 1.0; }
        double tk = Dbl((ulong)(0x3ff - k) << 52);
        return k < 20 ? (x - e + (1 - tk)) * twopk : (x - (e + tk) + 1) * twopk;
    }
    /// <summary>Hyperbolic tangent (musl tanh).</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] public static double Tanh(double x)
    {
        ulong u = Bits(x); bool sign = u >> 63 != 0; u &= ulong.MaxValue / 2; x = Dbl(u); uint w = (uint)(u >> 32); double t;
        if (w > 0x3fe193ea) { if (w > 0x40340000) t = double.IsNaN(x) ? x : 1; else { t = Expm1(2 * x); t = 1 - 2 / (t + 2); } }
        else if (w > 0x3fd058ae) { t = Expm1(2 * x); t = t / (t + 2); }
        else if (w >= 0x00100000) { t = Expm1(-2 * x); t = -t / (t + 2); }
        else t = x;
        return sign ? -t : t;
    }
}
