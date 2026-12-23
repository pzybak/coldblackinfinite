// The night sky of space, by direction in the system's axes: the Milky Way along the galactic plane with its bulge toward the core, faint nebulae, and the scattered unresolved stars.
// Shared by the sky (sky.gdshader) and the black hole's lens (hole.gdshader), which draws the same sky for light bent in from off the screen.
uniform mat3 to_space;
uniform float seed = 1.0;
uniform float bright = 1.0;
// the galactic plane: its pole (galactic north, in the system's axes), how far the band's middle is shifted toward the south by being above the plane (a sine), the way to the galaxy's core, and how bright the Milky Way is here
uniform vec3 pole = vec3(0.35, 0.82, 0.45);
uniform float band_shift = 0.0;
uniform vec3 core_dir = vec3(1.0, 0.0, 0.0);
uniform float mw_bright = 1.0;
// near the core: how tight the bulge looks (9 from home's distance, wider closer in), how far inside it the eye is (0 outside, 1 at the middle, where it glows all round), and how crowded the sky is with stars there
uniform float bulge_k = 9.0;
uniform float inside = 0.0;
uniform float crowd = 0.0;
float h31(vec3 p) { p = fract(p * 0.1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
// Whole numbers only: neighbouring cells must agree exactly on a shared corner, or the cloud shows a straight seam.
float hi(ivec3 p) { uvec3 q = uvec3(p) * uvec3(1597334673u, 3812015801u, 2798796415u); uint n = (q.x ^ q.y ^ q.z) * 1597334673u; n = (n ^ (n >> 15u)) * 2246822519u; n ^= n >> 13u; return float(n >> 8u) / 16777215.0; }
float n3(vec3 p) { ivec3 i = ivec3(floor(p)); vec3 f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hi(i), hi(i + ivec3(1,0,0)), f.x), mix(hi(i + ivec3(0,1,0)), hi(i + ivec3(1,1,0)), f.x), f.y), mix(mix(hi(i + ivec3(0,0,1)), hi(i + ivec3(1,0,1)), f.x), mix(hi(i + ivec3(0,1,1)), hi(i + ivec3(1,1,1)), f.x), f.y), f.z); }
float fb(vec3 p) { return n3(p) * 0.5 + n3(p * 2.03 + 1.7) * 0.25 + n3(p * 4.1 + 9.2) * 0.14 + n3(p * 8.3) * 0.08; }
vec3 stars(vec3 d, float scale, float cut, float size) {
	vec3 p = d * scale; vec3 i = floor(p); vec3 c = vec3(0.0);
	float h = h31(i + seed); if (h < cut) return c;
	vec3 o = vec3(h31(i + 3.1), h31(i + 7.7), h31(i + 13.3)) * 0.6 + 0.2; vec3 s = normalize(i + o); float a = length(d - s) * scale;
	float m = pow((h - cut) / (1.0 - cut), 5.0) * 3.0 + 0.12; float t = h31(i + 21.0);
	vec3 col = mix(vec3(1.0, 0.72, 0.5), vec3(0.65, 0.78, 1.0), smoothstep(0.2, 0.8, t)); return col * m * exp(-a * a * size);
}
// d: a unit direction in the system's axes
vec3 sky_at(vec3 d) {
	float lat = dot(d, normalize(pole)) + band_shift;
	float band = exp(-lat * lat * 16.0); float cl = fb(d * 3.2 + seed); float dust = smoothstep(0.42, 0.66, fb(d * 5.5 + 20.0 + seed));
	float toward = max(dot(d, normalize(core_dir)), 0.0); float bulge = mix(exp(-(1.0 - toward) * bulge_k), 1.0, inside) * exp(-lat * lat * 9.0 * (1.0 - 0.88 * inside));
	float density = (band * (0.35 + cl) * (0.55 + 0.9 * toward * toward) + bulge * 0.8 * (1.0 - 0.7 * inside)) * mw_bright; vec3 mw = mix(vec3(0.10, 0.085, 0.12), vec3(0.23, 0.17, 0.12), exp(-lat * lat * 60.0) + bulge * 0.5) * density * mix(1.0, 0.18, dust * band);
	vec3 neb = vec3(0.012, 0.03, 0.04) * smoothstep(0.5, 0.8, fb(d * 1.7 + 40.0 + seed));
	vec3 st = stars(d, 70.0, 0.965 - crowd * 0.01, 90.0) + stars(d, 190.0, 0.965 - band * 0.03 - crowd * 0.03, 60.0) * 0.6 + stars(d, 420.0, 0.985 - crowd * 0.05, 120.0) * 0.5 * crowd;
	// the black hole at the very middle: from far off only a small warm knot at the heart of the bulge, lost in its glow
	float knot = exp(-(1.0 - toward) * bulge_k * 260.0) * (1.0 - inside) * exp(-lat * lat * 400.0);
	return mw * 0.35 + neb + st + vec3(0.30, 0.22, 0.15) * knot * mw_bright;
}
