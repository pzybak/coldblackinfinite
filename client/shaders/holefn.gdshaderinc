// The black hole's disc and the bending of light by it, shared by its lens (hole.gdshader) and the fall into it (fall.gdshader). Lengths in horizon radii (rs).
uniform vec3 axis = vec3(0.0, 1.0, 0.0);   // the disc's axis: the gas goes round it anticlockwise seen from its tip
uniform float disc_in = 3.0; uniform float disc_out = 28.0;
uniform float glow = 6.0;          // the disc's brightness at its hottest
uniform float beam = 3.0;          // how strongly the shift brightens or dims: 4 is the true bolometric law; less is kinder to the eye
uniform float tint = 0.55;         // how much of the colour shift is shown
uniform float clock = 0.0;         // seconds, for the gas going round
// The colour of the gas at a temperature on a scale where 1 is the inner disc's hottest: dull red, orange, gold, white, and blue-white past it.
vec3 heat(float k) {
	vec3 c = mix(vec3(0.42, 0.06, 0.015), vec3(0.95, 0.32, 0.07), smoothstep(0.12, 0.4, k));
	c = mix(c, vec3(1.0, 0.58, 0.22), smoothstep(0.4, 0.68, k)); c = mix(c, vec3(1.0, 0.82, 0.58), smoothstep(0.68, 0.95, k)); c = mix(c, vec3(1.0, 0.95, 0.88), smoothstep(0.95, 1.25, k)); return mix(c, vec3(0.86, 0.91, 1.0), smoothstep(1.3, 1.8, k));
}
// Turns v toward the hole by a (radians), in the plane of v and pc (from the hole to the ray's nearest point).
vec3 bend(vec3 v, vec3 pc, float a) { float l = length(pc); if (l < 1e-6) return v; return normalize(v * cos(a) - pc / l * sin(a)); }
// The bend still to come for a ray at x going along v (unit) out to infinity, in the weak field: (1/b)(1 − s/√(s² + b²)).
float rest(vec3 x, vec3 v) { float s = dot(x, v); float b = length(cross(x, v)); return (1.0 - s / sqrt(s * s + b * b)) / max(b, 1e-4); }
// The gas at a point of the disc's plane: its glow (premultiplied) and how much it hides behind it.
vec4 gas(vec3 p, float lz) {
	float r = length(p); if (r < disc_in || r > disc_out) return vec4(0.0);
	float q = disc_in / r, prof = q * q * q * (1.0 - sqrt(q)) / 0.0567;   // 1 at its brightest, about 1.36 r_in
	float om = sqrt(0.5 / (r * r * r)), g = clamp(sqrt(1.0 - 1.5 / r) / (1.0 - om * lz), 0.15, 3.0);
	vec3 e1 = normalize(cross(axis, abs(axis.y) < 0.9 ? vec3(0.0, 1.0, 0.0) : vec3(1.0, 0.0, 0.0))), e2 = cross(axis, e1); float phi = atan(dot(p, e2), dot(p, e1));
	// streaks and lanes carried round at the gas's own pace, faded between two phases so they never shear past seeing
	float spin = 0.55 * pow(r, -1.5), lr = log(r); float t1 = fract(clock / 50.0), t2 = fract(clock / 50.0 + 0.5); float w = abs(t1 * 2.0 - 1.0);
	float a1 = phi - spin * (t1 - 0.5) * 50.0, a2 = phi - spin * (t2 - 0.5) * 50.0;
	float n1 = fb(vec3(cos(a1) * 2.2, sin(a1) * 2.2, lr * 7.0) + 3.0), n2 = fb(vec3(cos(a2) * 2.2, sin(a2) * 2.2, lr * 7.0) + 3.0); float n = mix(n1, n2, w);
	float lanes = 0.55 + 0.45 * sin(lr * 38.0 + n * 6.0); n = clamp(n * 1.6 - 0.25, 0.0, 1.0) * mix(0.75, 1.0, lanes);
	float edge = smoothstep(disc_in, disc_in * 1.08, r) * (1.0 - smoothstep(disc_out * 0.45, disc_out, r));
	float a = clamp(edge * (0.55 + 0.6 * n) * mix(1.0, 0.55, smoothstep(6.0, disc_out, r)), 0.0, 0.97);
	float k = pow(prof, 0.25) * mix(1.0, g, tint); float lum = glow * prof * pow(g, beam) * (0.45 + 0.9 * n) + 0.02 * glow * edge * n;
	return vec4(heat(k) * lum * a, a);
}
