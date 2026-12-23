// The black hole at the galaxy's middle (client/src/HoleView.cs): its shadow, its disc of hot gas, and everything behind it bent round it, traced ray by ray through Schwarzschild's geometry.
// Lengths are in horizon radii (rs). A ray is followed back from the eye: far from the hole its bend is worked out in one go (weak lensing, 2 rs over the miss distance in all); inside lens_r it is stepped
// along the true path of light (x'' = -3/2 h² x / r⁵, h its angular momentum), crossing the disc's plane as often as it goes round. Light that falls inside the horizon is black.
// The disc glows by Shakura and Sunyaev's law (flux as r⁻³(1 − √(r_in/r))), shifted by its own speed and the hole's pull: g = √(1 − 3/(2r)) / (1 − Ω L), so the side coming toward the eye is brighter and whiter.
// What lies behind is read from the picture where the bent ray still lands on it, and from the sky's own sums (skyfn.gdshaderinc) where it lands off the screen or behind the cockpit.
shader_type spatial;
render_mode unshaded, blend_mix, depth_test_disabled, depth_draw_never, shadows_disabled, cull_disabled, fog_disabled;
#include "res://shaders/skyfn.gdshaderinc"
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec3 hole;                 // the hole from the eye, in the picture's axes, rs
uniform vec3 axis = vec3(0.0, 1.0, 0.0);   // the disc's axis: the gas goes round it anticlockwise seen from its tip
uniform float hole_at = 30000.0;   // how far off the hole is drawn: anything drawn nearer stands in front of it
uniform float lens_r = 40.0;       // inside this the ray is stepped along
uniform float disc_in = 3.0; uniform float disc_out = 28.0;
uniform float glow = 6.0;          // the disc's brightness at its hottest
uniform float beam = 3.0;          // how strongly the shift brightens or dims: 4 is the true bolometric law; less is kinder to the eye
uniform float tint = 0.55;         // how much of the colour shift is shown
uniform float pix = 0.0013;        // radians a pixel
uniform float clock = 0.0;         // seconds, for the gas going round
uniform float shown = 1.0;
uniform float fog_t = 1.0;         // how much of what lies beyond the cockpit's own haze comes through it: the picture has it already, the disc and the sky worked out here do not

void vertex() { POSITION = vec4(VERTEX.xy, 1.0, 1.0); }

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
// What lies behind along a direction: the picture where the bent ray lands on it and nothing nearer stands there, else the sky.
vec3 behind(vec3 d, mat4 view, mat4 proj, mat4 iproj) {
	vec3 vv = mat3(view) * d; float k = 0.0; vec3 pic = vec3(0.0);
	if (vv.z < -0.01) { vec4 c = proj * vec4(vv, 1.0); vec2 uv = c.xy / c.w * 0.5 + 0.5; float m = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
		if (m > 0.0) { vec2 px = vec2(1.5) / vec2(textureSize(depth_tex, 0)); float z = max(max(texture(depth_tex, uv).r, texture(depth_tex, uv + vec2(px.x, 0.0)).r), max(texture(depth_tex, uv - vec2(px.x, 0.0)).r, max(texture(depth_tex, uv + vec2(0.0, px.y)).r, texture(depth_tex, uv - vec2(0.0, px.y)).r)));   /* the nearest of five: the edge of a strut is not let through */ vec4 q = iproj * vec4(uv * 2.0 - 1.0, max(z, 1e-7), 1.0); if (z <= 0.0 || length(q.xyz / q.w) >= hole_at * 0.98) { k = smoothstep(0.0, 0.03, m); pic = textureLod(screen_tex, uv, 0.0).rgb; } } }
	return k >= 1.0 ? pic : mix(sky_at(normalize(to_space * d)) * bright * fog_t, pic, k);
}

void fragment() {
	if (shown <= 0.0) discard;
	float z = texture(depth_tex, SCREEN_UV).r; vec4 v4 = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, max(z, 1e-7), 1.0); vec3 vd = v4.xyz / v4.w;
	if (z > 0.0 && length(vd) < hole_at * 0.98) discard;   // a ship, a station or the cockpit in front of it
	vec3 v = normalize(mat3(INV_VIEW_MATRIX) * vd), x = -hole; float s1 = dot(x, v), b = length(cross(x, v)), rc = length(x); vec3 pc = x - v * s1;
	if (rc > lens_r && (b > lens_r || s1 >= 0.0)) {   // never inside: bent in one go
		float a = (1.0 - s1 / sqrt(s1 * s1 + b * b)) / b; if (a < pix * 0.25) discard;
		ALBEDO = behind(bend(v, pc, a), VIEW_MATRIX, PROJECTION_MATRIX, INV_PROJECTION_MATRIX);
	} else {
		if (rc > lens_r) { float se = -sqrt(lens_r * lens_r - b * b); float a = ((1.0 - s1 / sqrt(s1 * s1 + b * b)) - (1.0 - se / sqrt(se * se + b * b))) / b; x = x + v * (se - s1); v = bend(v, pc, a); }   // to the edge, bent on the way
		vec3 hv = cross(x, v); float h2 = dot(hv, hv), lz = -dot(hv, axis); vec3 col = vec3(0.0); float through = 1.0; bool lost = true;
		for (int i = 0; i < 360; i++) {
			float r = length(x); if (r < 1.0) break; if (r > lens_r * 1.01 && dot(x, v) > 0.0) { lost = false; break; }
			float dt = clamp(0.11 * (r - 0.85), 0.012, 6.0); vec3 acc = -1.5 * h2 * x / pow(r, 5.0); vec3 xn = x + v * dt + 0.5 * acc * dt * dt; float rn = length(xn); vec3 an = -1.5 * h2 * xn / pow(max(rn, 0.5), 5.0); v += 0.5 * (acc + an) * dt;
			float d0 = dot(x, axis), d1 = dot(xn, axis); if (d0 * d1 < 0.0) { vec4 g = gas(mix(x, xn, d0 / (d0 - d1)), lz); col += through * g.rgb; through *= 1.0 - g.a; if (through < 0.01) break; }
			x = xn;
		}
		vec3 back = vec3(0.0); if (!lost && through >= 0.01) { vec3 vn = normalize(v); back = behind(bend(vn, x - vn * dot(x, vn), rest(x, vn)), VIEW_MATRIX, PROJECTION_MATRIX, INV_PROJECTION_MATRIX); }
		ALBEDO = col * fog_t + through * back;
	}
	ALPHA = shown;
}
