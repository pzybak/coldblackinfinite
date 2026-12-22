// The ground of a landable body, drawn in chunks (client/src/GroundView.cs). Colours come per vertex from the same function that bakes the far sphere's map;
// far off, the baked map takes over from the mesh, so the hand-over from the sphere does not show. Lunar light: half Lommel-Seeliger, so the disc stays flat-lit like the Moon's,
// and a sun shadow worked out per vertex by marching through the heights toward the sun, which reaches kilometres where the shadow map reaches metres.
shader_type spatial;
render_mode cull_disabled, ambient_light_disabled;
#include "res://shaders/regolith.gdshaderinc"
#include "res://shaders/clouds.gdshaderinc"
// where there is air (client/src/AirView.cs): light from the whole sky, cloud shadow, and water (COLOR.a under a half: the sea, deeper toward nothing)
uniform float worn = 0.0; uniform float sand = 0.0; uniform vec3 sky_light = vec3(0.0); uniform float cover = 0.0; uniform float cloud_h = 3.0; uniform float seed = 0.0; uniform float hours = 0.0; uniform float radius = 1000.0; uniform vec3 sun_body = vec3(0.0, 1.0, 0.0); uniform float eye_shade = 1.0; uniform bool sea = false; uniform float secs = 0.0; uniform float eye_sun = 1.0;   // how much the sun light was dimmed for the eye being in this body's shadow: put back here, since the ground has its own
varying float wet; varying float rough;
instance uniform vec3 base = vec3(0.0);   // the chunk's origin in the body's axes, modulo REG_SPAN: where the fine grain is measured from
uniform sampler2D albedo_map : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D normal_map : filter_linear_mipmap, repeat_enable;
uniform bool has_map = false;
uniform float map_from = 400000.0; uniform float map_full = 1000000.0;   // true distances, metres
instance uniform float scale = 1.0;   // each chunk is drawn with its distances times this, which puts it inside the camera's reach
uniform float near = 20000.0; uniform float squeeze = 1.0;   // then each vertex: true distance within near, distances beyond squeezed evenly, so neighbouring chunks meet without cracks
varying vec3 bp; varying vec3 bn; varying vec3 bdir; varying float vis; varying float sun_vis; varying vec2 town; varying vec2 plane; varying flat int city;
uniform vec4 port_g[2]; uniform vec4 port_f[2];   // each city's port grounds and forecourt on its plane: x0, x1, z0, z1
uniform float night = 0.0;   // how dark it is where the eye is: a city's street lights are on
vec3 lin(vec3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
/* A city's ground at a point on its plane, as Terrain.Lay: how far into its block from the street's edge (below nought on a street, m), and 0 a common block, 1 the port's lawns, 2 its forecourt. */
float line_w(float k) { return abs(mod(k, 5.0)) < 0.5 ? 30.0 : 16.0; }
vec2 lay(vec2 p, int c) {
	vec4 g = port_g[c], f = port_f[c];
	if (p.x > g.x && p.x < g.y && p.y > g.z && p.y < g.w) {
		if (p.x > f.x && p.x < f.y && p.y > f.z && p.y < f.w) return vec2(min(min(p.x - f.x, f.y - p.x), min(p.y - f.z, f.w - p.y)), 2.0);
		float ax = abs(p.x) - 15.0; if (p.y <= f.z && ax < 0.0) return vec2(ax, 0.0);
		float e = min(min(p.x - g.x, g.y - p.x), min(p.y - g.z, g.w - p.y)); if (p.y <= f.z) e = min(e, ax); return vec2(e, 1.0);
	}
	vec2 k = round(p / 120.0); vec2 dd = abs(p - k * 120.0) - vec2(line_w(k.x), line_w(k.y)) * 0.5; return vec2(min(dd.x, dd.y), 0.0);
}
/* How much of the stretch x-a..x+a lies within h of a line of the grid (streets every 120 m, and avenues every 600 m h+7 wide): the box filter of the streets, worked out exactly, so streets far off still show as the share of each pixel they cover. */
float lines(float x, float a, float P, float h) { float lo = x - a + h, hi = x + a + h; float F1 = floor(hi / P) * 2.0 * h + clamp(hi - floor(hi / P) * P, 0.0, 2.0 * h), F0 = floor(lo / P) * 2.0 * h + clamp(lo - floor(lo / P) * P, 0.0, 2.0 * h); return clamp((F1 - F0) / (2.0 * a), 0.0, 1.0); }
float st_cover(float x, float a, float h) { return clamp(lines(x, a, 120.0, h) + lines(x, a, 600.0, h + 7.0) - lines(x, a, 600.0, h), 0.0, 1.0); }
/* Value noise for the grain of a city's surfaces. */
float hh(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hh(i), hh(i + vec2(1, 0)), f.x), mix(hh(i + vec2(0, 1)), hh(i + vec2(1, 1)), f.x), f.y); }
/* A thin line of width w round 0 in coordinate x, antialiased by the pixel's size px; 0 once the pixel is much wider than the line. */
float stroke(float x, float w, float px) { return (1.0 - smoothstep(w * 0.5 - px, w * 0.5 + px, abs(x))) * (1.0 - smoothstep(w * 2.0, w * 8.0, px)); }
/* The close look of a city's ground at p on its plane (px: the pixel's size, m): grain and patching in the asphalt, lane lines, centre lines, and crossings of pale resin edged in lit lines (says how lit in lit), slab joints in the pavements, grass in the lawns. Changes col; says where paint is, for the normal. */
vec3 close_up(vec2 p, float px, float into, float kind, float u, vec3 col, inout float lit) {
	float fade = 1.0 - smoothstep(0.4, 2.5, px); if (fade <= 0.0) return col;
	vec2 k = round(p / 120.0), c = p - k * 120.0, hw = vec2(line_w(k.x), line_w(k.y)) * 0.5; bool zs = abs(c.x) < hw.x, xs = abs(c.y) < hw.y;
	vec3 out_c = col;
	if (into < 0.0 && kind < 0.5) {   // asphalt: patches, fine grain, the wear of tyres along each lane
		float g = vn(p * 0.35) * 0.6 + vn(p * 2.1) * 0.25 + vn(p * 9.0) * 0.15; out_c *= 0.82 + 0.32 * g; float patch = step(0.78, vn(p * 0.07 + 3.0)); out_c *= mix(1.0, 0.8, patch);
		if (zs != xs) {
			float across = zs ? c.x : c.y, along = zs ? c.y : c.x, w = zs ? hw.x : hw.y, ch = zs ? hw.y : hw.x, to = abs(along) - ch; float paint = 0.0;
			if (w > 10.0) { paint += stroke(abs(across) - 1.4, 0.15, px); paint += stroke(abs(across) - 7.5, 0.12, px) * step(fract(along / 9.0), 0.36); out_c = mix(out_c, lin(vec3(0.30, 0.32, 0.28)), (1.0 - smoothstep(1.2 - px, 1.2 + px, abs(across)))); }   // the avenue's median, its edge lines, the lane line between
			else paint += stroke(across, 0.12, px) * step(fract(along / 9.0), 0.36);   // a street's dashed centre line
			paint += stroke(abs(across) - (w - 0.45), 0.12, px);   // an edge line along each kerb
			float xw = (1.0 - smoothstep(1.0 - px, 1.0 + px, to)) + smoothstep(4.2 - px, 4.2 + px, to); if (xw < 1.0) out_c = mix(out_c, lin(vec3(0.5, 0.52, 0.54)) * (0.93 + 0.1 * vn(p * 1.3)), (1.0 - xw) * 0.85);   /* the crossing before the corner: a band of smooth pale resin, */
			float xe = max(stroke(to - 1.08, 0.07, px), stroke(to - 4.12, 0.07, px)) * (1.0 - smoothstep(w - 0.6, w - 0.4, abs(across))); lit = max(lit, xe * fade); paint = max(paint, xe * 0.6);   /* edged by two lit lines across the road */
			if (to > 4.6 && to < 5.0) paint = max(paint, step(0.0, across) * stroke(to - 4.8, 0.3, px));   // the line traffic slows to
			out_c = mix(out_c, lin(vec3(0.82, 0.82, 0.78)) * (0.85 + 0.15 * g), clamp(paint, 0.0, 1.0) * 0.9);
		}
	} else if (into < 0.25) out_c *= 0.92 + 0.12 * vn(p * 3.0);   // the kerb
	else if (into < 4.5 || kind > 1.5 || kind < 0.5 && u > 0.55) {   // paving: slabs with joints, each a shade of its own
		vec2 s = p / 1.5; vec2 id = floor(s); out_c *= 0.9 + 0.16 * hh(id) + 0.06 * vn(p * 4.0); vec2 f = abs(fract(s) - 0.5) * 1.5; float j = max(stroke(f.x - 0.75, 0.02, px), stroke(f.y - 0.75, 0.02, px)); out_c *= 1.0 - 0.35 * j;
	} else { float gr = vn(p * 0.6) * 0.5 + vn(p * 5.0) * 0.3 + vn(p * 23.0) * 0.2; out_c *= 0.75 + 0.5 * gr; out_c = mix(out_c, out_c * vec3(1.15, 1.05, 0.7), step(0.7, vn(p * 0.2 + 7.0)) * 0.5); }   // lawn and planted yards
	return mix(col, out_c, fade);
}
/* The light of the street lamps at p, 0 to about 1: lamps stand along both kerbs of every street, spaced evenly along each side of a block about 26 m apart (StreetView.Place), their heads 1.3 m in from the kerb over the road. */
float lamp_line(float across, float along, float hw, float a0, float a1, vec4 g, vec2 at, vec2 ax) {
	float L = a1 - a0; float n = max(1.0, floor(L / 26.0)), gap = L / n; float q = clamp(floor((along - a0) / gap), 0.0, n - 1.0); float s = 0.0;
	for (float dq = -1.0; dq <= 1.0; dq += 1.0) { float qq = q + dq; if (qq < 0.0 || qq > n - 1.0) continue; float la = a0 + gap * (qq + 0.5);
		for (float sd = -1.0; sd <= 1.0; sd += 2.0) { float lx = sd * (hw - 1.3); vec2 lp = at + ax * (la - along) + vec2(ax.y, ax.x) * (lx - across); if (lp.x > g.x + 3.0 && lp.x < g.y - 3.0 && lp.y > g.z + 3.0 && lp.y < g.w - 3.0) continue; vec2 d = vec2(la - along, lx - across); s += exp(-dot(d, d) / 32.0); } }
	return s;
}
float lamp_pool(vec2 p, vec4 g) {
	vec2 k = round(p / 120.0), c = p - k * 120.0, hw = vec2(line_w(k.x), line_w(k.y)) * 0.5; float s = 0.0; vec2 f = floor(p / 120.0);
	if (abs(c.x) < hw.x + 14.0) s += lamp_line(c.x, p.y, hw.x, f.y * 120.0 + line_w(f.y) * 0.5, (f.y + 1.0) * 120.0 - line_w(f.y + 1.0) * 0.5, g, p, vec2(0.0, 1.0));
	if (abs(c.y) < hw.y + 14.0) s += lamp_line(c.y, p.x, hw.y, f.x * 120.0 + line_w(f.x) * 0.5, (f.x + 1.0) * 120.0 - line_w(f.x + 1.0) * 0.5, g, p, vec2(1.0, 0.0));
	return s;
}
float cover2(vec2 p, vec2 a, float h) { return 1.0 - (1.0 - st_cover(p.x, a.x, h)) * (1.0 - st_cover(p.y, a.y, h)); }
void vertex() {
	bdir = vec3(UV.x, UV.y, UV2.x); vis = UV2.y; bp = VERTEX + base; bn = NORMAL; town = CUSTOM0.xy; plane = CUSTOM1.xy; city = int(round(CUSTOM0.z * 255.0));   // how built up; where on which city's plane
	vec3 v = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;   // once POSITION is written anywhere it must be written everywhere
	if (scale < 1.0) { v /= scale; float t = length(v); v *= t <= near ? 1.0 : (near + (t - near) * squeeze) / t; }   // far chunks only, which cast no shadow that matters
	POSITION = PROJECTION_MATRIX * vec4(v, 1.0);
}
void fragment() {
	vec3 col = lin(COLOR.rgb); vec3 n = NORMAL; float d = length(VERTEX) / scale; float sv = vis, alpha = COLOR.a; vec2 tw = town; float pool = 0.0, xlit = 0.0;
	if (has_map) {
		float w = smoothstep(map_from, map_full, d);
		if (w > 0.0) {
			vec3 p = normalize(bdir); float u1 = atan(p.x, p.z) / 6.2831853 + 0.5, u2 = fract(u1 + 0.5) - 0.5; vec2 uv = vec2(u1, acos(clamp(p.y, -1.0, 1.0)) / 3.14159265); vec2 gx = vec2(abs(dFdx(u1)) < abs(dFdx(u2)) ? dFdx(u1) : dFdx(u2), dFdx(uv.y)), gy = vec2(abs(dFdy(u1)) < abs(dFdy(u2)) ? dFdy(u1) : dFdy(u2), dFdy(uv.y));   /* the smaller of the two longitudes' steps, so the seam does not pick the smallest mip */
			vec4 mt = textureGrad(albedo_map, uv, gx, gy); vec3 mc = mt.rgb; alpha = mix(alpha, mt.a, w); vec3 mn = textureGrad(normal_map, uv, gx, gy).rgb * 2.0 - 1.0; vec3 mv = normalize(mat3(VIEW_MATRIX) * mat3(MODEL_MATRIX) * mn);
			col = mix(col, mc, w); n = normalize(mix(n, mv, w)); sv = mix(sv, 1.0, w); float mu = textureGrad(normal_map, uv, gx, gy).a; tw = mix(tw, vec2(mu * mu, 0.4 * mu * mu), w);
		}
	}
	if (tw.x > 0.0 && alpha >= 0.5) {   /* a city's streets, kerbs, pavements and yards: each pixel takes the share of each it covers, so they read the same near and far */
		vec2 l = lay(plane, city); vec2 a = max(fwidth(plane) * 0.5, vec2(0.02)); float u = tw.x;
		vec3 asphalt = lin(vec3(0.21, 0.21, 0.22)), pave = lin(vec3(0.55, 0.54, 0.51)), kerb = lin(vec3(0.62, 0.61, 0.58)), yard = l.y > 1.5 ? kerb : l.y > 0.5 ? lin(vec3(0.25, 0.34, 0.18)) : u > 0.55 ? lin(vec3(0.47, 0.46, 0.43)) : lin(vec3(0.29, 0.33, 0.22));
		float A, K, B;
		if (l.y > 0.5 || l.x < 0.0 && (abs(plane.x) < 16.0 && plane.y > port_g[city].z - 20.0 && plane.y < port_g[city].w)) { float fw = max(a.x, a.y) * 2.0; A = 1.0 - smoothstep(-fw, fw, l.x); K = 1.0 - smoothstep(0.25 - fw, 0.25 + fw, l.x); B = 1.0 - smoothstep(4.5 - fw, 4.5 + fw, l.x); }   /* the port's grounds, drawn as they are */
		else { vec4 g = port_g[city]; vec2 c = clamp(plane, g.xz, g.yw); float inside = 1.0 - smoothstep(0.0, max(a.x, a.y) * 2.0 + 1.0, length(plane - c)); A = cover2(plane, a, 8.0); K = cover2(plane, a, 8.25); B = cover2(plane, a, 12.5); A *= 1.0 - inside; K *= 1.0 - inside; B *= 1.0 - inside; yard = mix(yard, lin(vec3(0.25, 0.34, 0.18)), inside); }
		vec3 tc = asphalt * A + kerb * (K - A) + pave * (B - K) + yard * (1.0 - B); tc = close_up(plane, max(a.x, a.y) * 2.0, l.x, l.y, u, tc, xlit); xlit *= clamp(u * 5.0, 0.0, 1.0);
		col = mix(col, tc, clamp(u * 5.0, 0.0, 1.0)); tw.y = A; if (night > 0.0 && u > 0.05) { float fk = smoothstep(1.0, 4.0, max(a.x, a.y) * 2.0); pool = mix(fk < 1.0 ? lamp_pool(plane, port_g[city]) : 0.0, 0.3 * B, fk); }   /* far off, the pools' mean over the street and pavement, not nothing */
	}
	float px = reg_px(dFdx(bp), dFdy(bp)); wet = sea ? smoothstep(0.502, 0.499, alpha) : 0.0; rough = 0.5; if (px < 1.2 && wet < 1.0) {   /* close enough to see the soil itself */
		vec3 m = normalize(bn); vec4 r = regolith(bp, m, px, worn, sand); float soil = 1.0 - smoothstep(0.0, 0.25, tw.x); n = normalize(n - normalize(mat3(VIEW_MATRIX) * mat3(MODEL_MATRIX) * (r.xyz + 1e-7)) * length(r.xyz) * soil); col *= mix(1.0, r.w, soil);   /* a city's ground is paved, not soil */
	}
	vec3 up = normalize(mat3(VIEW_MATRIX) * mat3(MODEL_MATRIX) * bdir); vec3 shine = vec3(0.0);
	if (wet > 0.0) {   /* waves: whole numbers of them to the span, so chunks agree */
		vec3 g = vec3(0.0); const vec3 K[8] = { vec3(2, 1, 1), vec3(-1, 3, 2), vec3(4, -2, 5), vec3(-7, 5, 3), vec3(11, 4, -9), vec3(-13, 17, 8), vec3(29, -19, 23), vec3(-37, 41, 31) };
		for (int i = 0; i < 8; i++) { float k = length(K[i]) * 0.0981748; g += K[i] / length(K[i]) * cos(dot(K[i], bp) * 0.0981748 + secs * sqrt(9.0 * k)) * 0.07 * reg_w(6.2831853 / k, px); }
		vec3 b = normalize(bdir); g -= b * dot(b, g); vec3 wn = normalize(up - mat3(VIEW_MATRIX) * mat3(MODEL_MATRIX) * g); rough = mix(0.10, 0.22, smoothstep(0.05, 30.0, px));
		float deep = (0.5 - alpha) * 200.0; vec3 water = mix(col * 0.5, vec3(0.006, 0.028, 0.040), 1.0 - exp(-max(deep, 0.0) * 0.35)); float fr = 0.02 + 0.98 * pow(1.0 - max(dot(wn, VIEW), 0.0), 5.0); fr = min(fr, 0.75);
		col = mix(col, water, wet); n = normalize(mix(n, wn, wet)); shine = sky_light * fr * 1.2 * wet;
	}
	if (cover > 0.0) { vec3 p = normalize(bdir); float ms = max(dot(p, sun_body), 0.06); sv *= (1.0 - 0.8 * cl_cover(normalize(p + (sun_body - p * ms) * cloud_h / (radius * ms)), seed, cover, hours, radius, max(d * 0.000002, 0.4))) / max(eye_shade, 0.1); }
	sun_vis = sv / max(eye_sun, 0.002); ALBEDO = col; NORMAL = n; ROUGHNESS = 1.0; METALLIC = 0.0; SPECULAR = 0.0; EMISSION = col * 0.0025 + col * sky_light * (0.55 + 0.45 * dot(n, up)) + shine + vec3(1.0, 0.64, 0.33) * (tw.y * 0.012 + tw.x * 0.012) * night + col * vec3(1.0, 0.8, 0.58) * pool * night * 8.0 + vec3(0.45, 0.85, 1.0) * xlit * (0.25 + 2.2 * night);
}
void light() {
	float nl = dot(NORMAL, LIGHT); if (nl > 0.0) { float nv = max(dot(NORMAL, VIEW), 0.0); float brdf = mix(nl, 2.0 * nl / (nl + nv + 1e-4), mix(0.6, 0.15, worn));
	if (wet > 0.0) { vec3 h = normalize(LIGHT + VIEW); float nh = max(dot(NORMAL, h), 0.0), a2 = rough * rough, q = nh * nh * (a2 - 1.0) + 1.0; SPECULAR_LIGHT += LIGHT_COLOR / PI * ATTENUATION * sun_vis * wet * nl * min(a2 / (q * q * 4.0 * max(nv, 0.15)), 80.0) * (0.02 + 0.98 * pow(1.0 - max(dot(VIEW, h), 0.0), 5.0)); } DIFFUSE_LIGHT += LIGHT_COLOR / PI * brdf * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sun_vis : 1.0); }
}
