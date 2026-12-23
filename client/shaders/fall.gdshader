// Falling into the Anchor (client/src/Fall.cs, FallView.cs): everything outside the cockpit, from the last stable orbit down through the horizon to the end.
// Outside the horizon each pixel's light is traced back past the hole from an eye hovering at r rs. The view direction is the eye's own (a static observer's), turned into the photon's impact parameter b = r sinψ / √(1 − 1/r),
// and the path is stepped in the orbital plane by Binet's equation, u'' = −u + 3/2 u² (u = 1/r): so the shadow swells round the ship, the photon ring sweeps past at 1.5 rs, and the outside universe closes into a circle overhead
// (its rim where the light skims the photon sphere, crowded with the disc's images), its light blueshifted and brightened by the fall into the well (1/√(1 − 1/r)), the outside's clock racing.
// Past the horizon nothing physical is left to trace: the picture at the horizon is squeezed toward the way out, the circle shrinks, is drawn out into a thread by the tide and goes out to a point.
shader_type spatial;
render_mode unshaded, blend_mix, depth_test_disabled, depth_draw_never, shadows_disabled, cull_disabled, fog_disabled;
#include "res://shaders/skyfn.gdshaderinc"
#include "res://shaders/holefn.gdshaderinc"
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec3 way_out = vec3(0.0, 1.0, 0.0);   // straight up out of the well, away from the hole, in the picture's axes
uniform vec3 slit = vec3(0.0, 1.0, 0.0);      // the way the tide draws the last light out, in the picture's axes
uniform float r = 3.0;          // the eye's distance from the hole, rs (outside the horizon)
uniform float squeeze = 1.0;    // past the horizon: how much of the picture's width about the way out is left
uniform float stretch = 0.0;    // the tide: the circle drawn out along the slit and thinned across it
uniform float spin = 0.0;       // radians: the outside sky turning about the way out, its clock racing
uniform float gain = 1.0;       // the light as a whole
uniform float spark = 0.0;      // the last point of light, at the way out
uniform float pix = 0.0013;     // radians a pixel
uniform float near_cut = 2000.0;    // anything drawn nearer than this is the cockpit and the ship round it; the stars and bodies beyond are drawn over

void vertex() { POSITION = vec4(VERTEX.xy, 1.0, 1.0); }

// Blueshifted light, toned for the eye: brighter by g^p and whiter, then bluer.
vec3 shift(vec3 c, float g, float p) {
	float k = max(g - 1.0, 0.0); float l = dot(c, vec3(0.3, 0.55, 0.15));
	vec3 hue = mix(c, vec3(l) * vec3(1.0, 0.97, 0.94), smoothstep(0.8, 4.0, k)); hue = mix(hue, vec3(l) * vec3(0.52, 0.72, 1.25), smoothstep(3.5, 9.0, k)); return hue * pow(g, p);
}
// The outside sky along d (system axes after the turn): its stars and its diffuse glow apart, so the blueshift can sharpen the one and leave the other.
vec3 sky_split(vec3 d, float g) {
	vec3 all = sky_at(d); vec3 st = stars(d, 70.0, 0.965 - crowd * 0.01, 90.0) + stars(d, 190.0, 0.965 - crowd * 0.03, 60.0) * 0.6 + stars(d, 420.0, 0.985 - crowd * 0.05, 120.0) * 0.5 * crowd;
	vec3 haze = max(all - st, vec3(0.0)); return shift(st, g, 1.1) * 1.6 + shift(haze, g, 0.45) * 0.6;
}

// Inside the last stable orbit the gas no longer orbits: it spirals in with the ship, thin streams drawn out round the hole, dimmer than the disc and hotter for the pull.
vec4 plunge(vec3 p, float lz) {
	float rr = length(p); if (rr >= disc_in || rr < 1.02) return vec4(0.0);
	vec3 e1 = normalize(cross(axis, abs(axis.y) < 0.9 ? vec3(0.0, 1.0, 0.0) : vec3(1.0, 0.0, 0.0))), e2 = cross(axis, e1); float phi = atan(dot(p, e2), dot(p, e1));
	float wind = phi + 2.2 * log(rr) - clock * 0.02 * pow(rr, -1.5); float n = fb(vec3(cos(wind) * 3.0, sin(wind) * 3.0, rr * 2.5) + 11.0); float streak = smoothstep(0.45, 0.8, n) * (0.6 + 0.4 * sin(wind * 9.0 + n * 5.0));
	float om = sqrt(0.5 / (rr * rr * rr)), g = clamp(sqrt(max(1.0 - 1.0 / rr, 0.02)) / max(1.0 - om * lz * 0.6, 0.2), 0.1, 1.3);
	float a = clamp(streak * 0.45 * smoothstep(1.02, 1.4, rr) * smoothstep(disc_in, disc_in * 0.8, rr) + streak * 0.2 * (1.0 - smoothstep(disc_in * 0.8, disc_in, rr)), 0.0, 0.8);
	return vec4(heat(0.62 * mix(1.0, g, tint)) * glow * 0.16 * pow(g, beam) * a, a);
}

// The light reaching an eye hovering r rs out, looking along w (its own frame, unit): the disc each time the path crosses its plane, and the sky if the path gets away.
vec3 trace(vec3 o, vec3 w, float g) {
	float nr = dot(w, o); vec3 tv = w - o * nr; float nt = length(tv); float f = 1.0 - 1.0 / r;
	if (nt < 1e-5) { if (nr <= 0.0) return vec3(0.0); vec3 d = o; return sky_split(normalize(to_space * d), g); }
	vec3 et = tv / nt; float b = r * nt / sqrt(f); float lz = -dot(cross(o, et) * b, axis); float ao = dot(o, axis), at = dot(et, axis);
	float u = 1.0 / r, up = -sqrt(f) * nr / (r * nt), ph = 0.0; vec3 col = vec3(0.0); float through = 1.0; bool away = false; float side = ao;
	for (int i = 0; i < 420; i++) {
		if (u >= 1.0) break; if (u < 0.025 && up < 0.0) { away = true; break; }
		float h = clamp(0.05 / max(abs(up) * 2.0 + u, 0.05), 1e-6, 0.09);
		float a0 = -u + 1.5 * u * u; float un = u + up * h + 0.5 * a0 * h * h; float a1 = -un + 1.5 * un * un; up += 0.5 * (a0 + a1) * h; float pn = ph + h;
		float sn = cos(pn) * ao + sin(pn) * at;
		if (side * sn < 0.0) { float k = side / (side - sn); float pc = mix(ph, pn, k), uc = mix(u, un, k); vec3 at3 = (cos(pc) * o + sin(pc) * et) / max(uc, 1e-4); vec4 q = gas(at3, lz) + plunge(at3, lz); col += through * q.rgb; through *= 1.0 - q.a; if (through < 0.01) break; }
		side = sn; u = un; ph = pn;
	}
	col = shift(col, g, 0.35);
	if (!away || through < 0.01) return col;
	vec3 P = (cos(ph) * o + sin(ph) * et) / u, V = normalize((-sin(ph) * o + cos(ph) * et) / u - (cos(ph) * o + sin(ph) * et) * up / (u * u));
	float a = rest(P, V); vec3 pc = P - V * dot(P, V); vec3 d = normalize(V * cos(a) - normalize(pc + vec3(1e-6)) * sin(a));
	vec3 so = normalize(way_out); float c = cos(spin), s = sin(spin); d = d * c + cross(so, d) * s + so * dot(so, d) * (1.0 - c);   // the sky turning about the way out: the outside's clock racing
	return col + through * sky_split(normalize(to_space * d), g);
}

void fragment() {
	float z = texture(depth_tex, SCREEN_UV).r; vec4 v4 = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, max(z, 1e-7), 1.0); vec3 vd = v4.xyz / v4.w;
	if (z > 0.0 && length(vd) < near_cut) discard;   // the cockpit, and the ship round the eye
	vec3 v = normalize(mat3(INV_VIEW_MATRIX) * vd), o = normalize(way_out);
	// past the horizon: the picture squeezed toward the way out, and drawn out along the slit by the tide
	vec3 e1 = normalize(slit - o * dot(slit, o) + vec3(1e-5, 0.0, 0.0)), e2 = cross(o, e1);
	float th = acos(clamp(dot(v, o), -1.0, 1.0)); vec2 p = vec2(dot(v, e1), dot(v, e2)); p = length(p) > 1e-6 ? normalize(p) * th : vec2(0.0);
	vec2 sc = vec2(squeeze * (1.0 + stretch * 6.0), squeeze * max(1.0 - stretch * 0.9, 0.04)); vec2 q = p / sc; float tq = length(q);
	float esc = 2.598 * sqrt(max(1.0 - 1.0 / r, 0.0)) / r, cap = r < 1.5 ? asin(clamp(esc, 0.0, 1.0)) : 3.14159 - asin(clamp(esc, 0.0, 1.0));   // the edge of the way out, from the eye
	vec3 col = vec3(0.0);
	if (tq < 3.14159 && gain > 1e-3) {
		vec2 qn = tq > 1e-6 ? q / tq : vec2(1.0, 0.0); vec3 w = o * cos(tq) + (e1 * qn.x + e2 * qn.y) * sin(tq);
		float g = 1.0 / sqrt(max(1.0 - 1.0 / r, 1e-4)), pack = 1.0 / squeeze;
		col = trace(o, w, g);
		// the rim, where light skims the photon sphere: every image of the sky and the disc crowded into a thin bright ring
		float rim = exp(-pow((tq - cap) / max(cap * 0.018, 0.0015), 2.0)) * smoothstep(1.6, 1.15, r);
		col += vec3(1.0, 0.8, 0.55) * mix(vec3(1.0), vec3(0.72, 0.84, 1.15), smoothstep(1.3, 1.02, r)) * rim * 0.6 * pow(g, 0.5);
		// past the horizon the whole outside packed ever tighter: brighter, and a glow at its heart
		col *= pow(pack, 1.25); col += vec3(0.5, 0.62, 0.9) * 0.05 * (pack - 1.0) * exp(-tq * tq / (cap * cap * 0.4)) * step(tq, cap);
		col += vec3(0.45, 0.62, 1.0) * 0.06 * pow(pack, 1.2) * exp(-max(tq - cap, 0.0) / max(cap * 0.3, 0.003)) * step(cap, tq) * step(squeeze, 0.999);
		// the thread: brightest along its spine
		col *= 1.0 + stretch * 8.0 * exp(-abs(q.y) * 6.0 / max(cap, 0.01));
	}
	ALBEDO = col * gain + vec3(0.7, 0.82, 1.0) * spark * (exp(-th * th / (pix * pix * 3.0)) + 0.06 * exp(-th / (pix * 7.0)));   // the last point of light, and its glow in the eye
	ALPHA = 1.0;
}
