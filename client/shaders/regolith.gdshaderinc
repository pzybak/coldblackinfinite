// Moon soil close up, shared by the ground and the rocks on it: what is too small for the meshes, as a slope to tilt the normal with and a brightness.
// p is metres in the body's axes, taken modulo REG_SPAN (so single precision holds up), and everything here repeats after REG_SPAN exactly, so chunks with different origins meet without a seam.
const float REG_SPAN = 64.0;
uint reg_h(ivec3 c, int cells, uint s) { uvec3 q = uvec3(c & ivec3(cells - 1)) * uvec3(1597334673u, 3812015801u, 2798796415u); uint n = (q.x ^ q.y ^ q.z ^ s) * 1597334673u; n = (n ^ (n >> 15u)) * 2246822519u; n ^= n >> 13u; return n * 3266489917u; }
vec3 reg_g(uint h) { return vec3(float(h & 1023u), float((h >> 10u) & 1023u), float((h >> 20u) & 1023u)) / 511.5 - 1.0; }
// gradient noise and its slope: xyz slope per cell, w value
vec4 reg_n(vec3 x, int cells, uint s) {
	vec3 fl = floor(x), f = x - fl; ivec3 i = ivec3(fl); vec3 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0), du = 30.0 * f * f * (f * (f - 2.0) + 1.0);
	vec3 ga = reg_g(reg_h(i, cells, s)), gb = reg_g(reg_h(i + ivec3(1, 0, 0), cells, s)), gc = reg_g(reg_h(i + ivec3(0, 1, 0), cells, s)), gd = reg_g(reg_h(i + ivec3(1, 1, 0), cells, s));
	vec3 ge = reg_g(reg_h(i + ivec3(0, 0, 1), cells, s)), gf = reg_g(reg_h(i + ivec3(1, 0, 1), cells, s)), gg = reg_g(reg_h(i + ivec3(0, 1, 1), cells, s)), gh = reg_g(reg_h(i + ivec3(1, 1, 1), cells, s));
	float va = dot(ga, f), vb = dot(gb, f - vec3(1, 0, 0)), vc = dot(gc, f - vec3(0, 1, 0)), vd = dot(gd, f - vec3(1, 1, 0)), ve = dot(ge, f - vec3(0, 0, 1)), vf = dot(gf, f - vec3(1, 0, 1)), vg = dot(gg, f - vec3(0, 1, 1)), vh = dot(gh, f - vec3(1, 1, 1));
	vec3 g = mix(mix(mix(ga, gb, u.x), mix(gc, gd, u.x), u.y), mix(mix(ge, gf, u.x), mix(gg, gh, u.x), u.y), u.z);
	vec3 d = vec3(mix(mix(vb - va, vd - vc, u.y), mix(vf - ve, vh - vg, u.y), u.z), mix(mix(vc - va, vd - vb, u.x), mix(vg - ve, vh - vf, u.x), u.z), mix(mix(ve - va, vf - vb, u.x), mix(vg - vc, vh - vd, u.x), u.y));
	return vec4(g + du * d, mix(mix(mix(va, vb, u.x), mix(vc, vd, u.x), u.y), mix(mix(ve, vf, u.x), mix(vg, vh, u.x), u.y), u.z));
}
// little craters, one at most to a cell of a 3D grid, each a worn bowl with a low rim: the slope they give
vec3 reg_pits(vec3 x, int cells, uint s, vec3 n) {
	vec3 q = x - 0.5; ivec3 b = ivec3(floor(q)); vec3 g = vec3(0.0);
	for (int k = 0; k < 8; k++) {
		ivec3 c = b + ivec3(k & 1, (k >> 1) & 1, k >> 2); uint h = reg_h(c, cells, s); if ((h >> 30u) == 0u) continue; vec3 o = vec3(c) + 0.5 + 0.25 * reg_g(h); vec3 d = x - o; float up = dot(d, n); if (abs(up) > 0.25) continue;
		d -= n * up; float big = float((h >> 5u) & 255u) / 255.0, r = (0.07 + 0.2 * big * big) * (1.0 - abs(up) * 4.0), t = length(d) / max(r, 1e-3); if (t > 1.7) continue;
		float young = 0.25 + 0.75 * float((h >> 13u) & 255u) / 255.0; float sl = t < 1.0 ? 0.95 * t * smoothstep(1.0, 0.8, t) : -0.35 * smoothstep(1.0, 1.15, t) * smoothstep(1.7, 1.2, t); g += d / max(t * r, 1e-4) * sl * young;
	}
	return g;
}
float reg_w(float wave, float px) { return smoothstep(0.45, 0.14, px / wave); }   // a feature fades out as it gets down to a few pixels
// ground to a pixel, leaning to the long way across it: seen at a low angle, the grain goes before it turns into streaks
float reg_px(vec3 dx, vec3 dy) { float a = length(dx), b = length(dy); return pow(max(a, b), 0.8) * pow(min(a, b), 0.2) + 1e-5; }
// px: metres of ground to a pixel. xyz: slope (metres up per metre, along the ground), w: brightness, about 1
// worn: 0 for the Moon's, cratered down to the smallest size; 1 where there is air, with no little craters; sand: how much of it lies in ripples
vec4 regolith(vec3 p, vec3 n, float px, float worn, float sand) {
	vec3 g = vec3(0.0); float b = 0.0; float w;
	w = reg_w(8.0, px); if (w > 0.0) { vec4 a = reg_n(p * 0.125, 8, 11u); g += a.xyz * 0.035 * w; b += a.w * 0.10 * w; }
	w = reg_w(2.0, px); if (w > 0.0) { vec4 a = reg_n(p * 0.5, 32, 12u); g += a.xyz * 0.06 * w; b += a.w * 0.10 * w; }
	w = reg_w(0.5, px); if (w > 0.0) { vec4 a = reg_n(p * 2.0, 128, 13u); g += a.xyz * 0.09 * w; b += a.w * 0.10 * w; }
	w = reg_w(0.125, px); if (w > 0.0) { vec4 a = reg_n(p * 8.0, 512, 14u); g += a.xyz * 0.13 * w; b += a.w * 0.14 * w; }
	w = reg_w(0.03125, px); if (w > 0.0) { vec4 a = reg_n(p * 32.0, 2048, 15u); g += a.xyz * 0.16 * w; b += a.w * 0.2 * w; }
	w = reg_w(0.0078, px); if (w > 0.0) { vec4 a = reg_n(p * 128.0, 8192, 16u); g += a.xyz * 0.16 * w; b += a.w * 0.2 * w; }
	if (sand > 0.0) { w = reg_w(0.16, px) * sand; if (w > 0.0) { vec4 a = reg_n(p * 0.5, 32, 31u); float q = (p.y * 6.0 + p.x * 2.0 + p.z) * 6.2831853 + a.w * 9.0; g += vec3(2.0, 6.0, 1.0) / 6.4 * cos(q) * 0.22 * w; b += sin(q) * 0.05 * w; } }
	if (worn < 0.5) {
	w = reg_w(1.2, px); if (w > 0.0) g += reg_pits(p * 0.25, 16, 21u, n) * 0.75 * w;
	w = reg_w(0.3, px); if (w > 0.0) g += reg_pits(p, 64, 22u, n) * 0.6 * w;
	w = reg_w(0.08, px); if (w > 0.0) g += reg_pits(p * 4.0, 256, 23u, n) * 0.5 * w;
	}
	return vec4(g - n * dot(g, n), 1.0 + b);
}
