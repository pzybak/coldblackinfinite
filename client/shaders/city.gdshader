// The buildings of a city (client/src/CityView.cs). Each instance is one of a few flat-faced shapes within -1..1 across and 0..1 up, stretched to the building: INSTANCE_CUSTOM x its half width across, y along, z its height, in metres,
// w its kind (whole part: glass, offices, flats, houses, works, podium, bridge, spire; see Terrain.Kinds) plus a number of its own (fraction). COLOR is its own colour (sRGB).
// The faces are drawn here, as building skins of a far century: glazing in long ribbons and unbroken curtains, ceramic and composite panels with fine seams, light strips along the floor slabs, crowns that glow at night.
shader_type spatial;
render_mode ambient_light_disabled;
uniform vec3 sky_light = vec3(0.0); uniform float eye_sun = 1.0;   // as the ground's: light from the sky, and the dimming for the eye in the body's shadow put back
uniform float night = 0.0;   // 0 by day, 1 once the sun is well down
uniform float sealed = 0.0;  // 1 where people are sealed in from the air: fewer, smaller openings, more panel
uniform float fade = 20000.0;   // buildings sink into the ground at the edge of their reach rather than pop
uniform float secs = 0.0;
uniform vec3 front_c = vec3(0.0); uniform float front_r = 0.0;   // within front_r of front_c the ground storeys of buildings that can take them are modelled (client/src/FrontView.cs), so not drawn here
varying vec3 op; varying vec3 on; varying flat vec4 own; varying flat float fronted; varying vec3 dims; varying float glassy; varying float sun_vis;
vec3 lin(vec3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float h21(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
void vertex() {
	op = VERTEX; on = NORMAL;
	if (COLOR.a < 0.9) {   // a turning tower: each floor turned a little on the one below, a quarter turn top to bottom, narrowed to keep within its plot
		float an = (VERTEX.y - 0.5) * 1.2 * (fract(INSTANCE_CUSTOM.w * 7.0) < 0.5 ? 1.0 : -1.0); mat2 r = mat2(vec2(cos(an), sin(an)), vec2(-sin(an), cos(an)));
		vec2 ab = INSTANCE_CUSTOM.xy; VERTEX.xz = r * (VERTEX.xz * ab) / ab * 0.72; NORMAL.xz = r * (NORMAL.xz / ab) * ab; }
	fronted = COLOR.a > 0.97 && length(MODEL_MATRIX[3].xyz - front_c) < front_r ? 1.0 : 0.0;
	own = INSTANCE_CUSTOM; dims = vec3(own.x, own.z, own.y); mat3 m = mat3(MODEL_MATRIX); vec3 s2 = vec3(dot(m[0], m[0]), dot(m[1], m[1]), dot(m[2], m[2])); NORMAL = normalize(NORMAL / s2);
	float far = length((VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.0)).xyz); VERTEX.y *= smoothstep(fade, fade * 0.9, far);
}
// a soft-edged band: 1 inside [a, b], antialiased by the pixel's size
float band(float x, float a, float b, float px) { return smoothstep(a - px, a + px, x) * smoothstep(b + px, b - px, x); }
float pane(vec2 c, vec2 cell, vec2 win, float sill, vec2 px) { vec2 q = c - vec2((cell.x - win.x) * 0.5, sill); vec2 a = smoothstep(-px, px, q) * smoothstep(-px, px, win - q); return a.x * a.y; }
void fragment() {
	int kind = int(floor(own.w)); float look = fract(own.w); vec3 base = lin(COLOR.rgb); vec3 col = base; float rough = 0.7, lit = 0.0, glass = 0.0, glow = 0.0; vec3 glowc = vec3(0.75, 0.88, 1.0);
	vec3 pm = op * dims;   // metres from the middle of the footing
	if (on.y > 0.6) {   // roofs: service decks, panel and solar
		vec2 r = pm.xz; float g = h21(floor(r * 0.33) + look * 97.0); col = mix(lin(vec3(0.30, 0.31, 0.32)), lin(vec3(0.40, 0.41, 0.42)), g * 0.5);
		if (kind == 3 || kind == 2 && look > 0.5) { float cell = step(0.12, fract(r.x * 0.6)) * step(0.12, fract(r.y * 0.9)); col = mix(col, lin(vec3(0.08, 0.10, 0.16)), cell * 0.85); rough = mix(0.8, 0.25, cell); glass = cell * 0.6; }
		rough = max(rough, 0.6);
	} else {
		vec2 rn = normalize(vec2(on.x / max(dims.x, 0.01), on.z / max(dims.z, 0.01))); vec2 t = vec2(-rn.y, rn.x); float face = floor(atan(rn.y, rn.x) * 2.546 + 0.5);
		float u = dot(pm.xz, t) + face * 37.0, v = pm.y - 2.5, H = dims.y - 2.5; float px = max(fwidth(u), fwidth(v)) * 0.75 + 1e-4;
		float fh = kind == 2 || kind == 3 ? 3.2 : 3.9, gnd = kind == 3 ? 3.2 : kind == 2 ? 4.5 : 6.0; if (fronted > 0.5 && v < gnd) discard; float fl = v < gnd ? -1.0 : floor((v - gnd) / fh), fv = v < gnd ? v : mod(v - gnd, fh);
		float k = h21(vec2(floor(u / 2.4), fl) + look * 131.0 + face); float melt = smoothstep(0.35, 1.4, px / 0.9);   // far off, fine detail melts into its mean
		float w = 0.0, avg = 0.5;
		if (kind == 0 || kind == 6) {   // an unbroken curtain of glass: slim vertical fins, a slab edge at each floor carrying a light strip
			float fin = band(mod(u, 1.6), 0.0, 0.07, px), slab = band(fv, 0.0, 0.32, px); w = (1.0 - fin) * (1.0 - slab); avg = 0.85; col = base * 0.9;
			if (mod(fl, 4.0) == 3.0 || kind == 6) glow = max(glow, band(fv, 0.08, 0.2, px) * (1.0 - melt * 0.7));
			if (kind == 6) glowc = vec3(0.55, 0.85, 1.0);
		} else if (kind == 1) {   // ceramic panel with ribbon glazing: long bands of glass between thick white spandrels, a shadow gap at each panel seam
			w = band(fv, 1.0, 3.0, px); avg = 0.5; float seam = band(mod(u, 4.8), 0.0, 0.05, px) * (1.0 - w); col = mix(col, col * 0.62, seam);
			glow = band(fv, 3.55, 3.66, px) * step(0.55, h21(vec2(look, face)));
		} else if (kind == 2) {   // dwellings in stacked modules: deep-set glazing, terrace edges, an accent panel here and there
			vec2 c = vec2(mod(u, 4.2), fv); w = pane(c, vec2(4.2, fh), vec2(sealed > 0.5 ? 1.4 : 2.6, sealed > 0.5 ? 1.1 : 2.1), 0.5, vec2(px)); avg = sealed > 0.5 ? 0.12 : 0.35;
			float terr = band(fv, 0.0, 0.22, px); col = mix(col, col * 1.08, terr); float acc = step(0.86, h21(vec2(floor(u / 4.2), floor(fl / 2.0)) + look)); col = mix(col, mix(lin(vec3(0.55, 0.33, 0.22)), lin(vec3(0.25, 0.42, 0.45)), look), acc * (1.0 - w) * 0.8);
			glow = terr * band(fv, 0.06, 0.12, px) * 0.4;
		} else if (kind == 3) {   // low homes: a wide window each, a lit lintel strip
			vec2 c = vec2(mod(u, 6.0), fv); w = pane(c, vec2(6.0, fh), vec2(3.0, 1.9), 0.6, vec2(px)); avg = 0.2; glow = band(fv, 2.65, 2.72, px) * 0.6;
		} else if (kind == 4) {   // works: ribbed composite sheet, a high clerestory, a light strip at the eaves, big doors
			float rib = 0.5 + 0.5 * cos(u * 6.2831853 / 0.6); col *= mix(0.9, 1.06, mix(rib, 0.5, melt)); w = band(v, H - 2.6, H - 1.4, px); avg = 0.08; glow = band(v, H - 0.7, H - 0.5, px);
			if (v < 6.0 && mod(u, 30.0) < 8.0) col *= 0.5;
		} else if (kind == 5) {   // the podium: a glazed street front, then a deep blank band where its signs run
			w = v < gnd - 0.8 ? 1.0 - band(mod(u, 6.0), 0.0, 0.12, px) : band(fv, 0.9, 3.0, px) * 0.0; avg = 0.4; glow = band(v, gnd - 0.55, gnd - 0.25, px) * 0.8; glowc = mix(vec3(1.0, 0.72, 0.42), vec3(0.6, 0.9, 1.0), step(0.5, look));
		} else {   // a spire: plated, with the beacon at its tip
			col = base; w = 0.0; float tip = smoothstep(dims.y * 0.93, dims.y * 0.95, pm.y); glow = tip * (0.5 + 0.5 * step(0.5, fract(secs * 0.5 + look))) * 3.0; glowc = vec3(1.0, 0.15, 0.1);
		}
		if (sealed > 0.5 && kind != 0 && kind != 6) { w *= 0.55; avg *= 0.55; }
		w = mix(w, avg, melt); glow *= 1.0 - melt * 0.5;
		// the crown of a tall building: a lit band at the top
		if (dims.y > 60.0 && kind < 2) glow = max(glow, band(v, H - 1.2, H - 0.5, px) * 1.6);
		vec3 tint = kind == 0 || kind == 6 ? mix(lin(vec3(0.30, 0.40, 0.48)), lin(vec3(0.38, 0.42, 0.40)), look) : lin(vec3(0.16, 0.19, 0.22));
		float share = mix(0.02, 0.22, night) * (kind == 4 ? 0.2 : 1.0); lit = step(1.0 - share, k) * w * (0.4 + 0.6 * fract(k * 7.31)); lit = mix(lit, share * avg * 0.7, melt);
		col = mix(col * (0.95 + 0.07 * h21(vec2(fl, look * 77.0))), tint, w); glass = w; rough = mix(0.55, 0.06, w);
		col *= mix(1.0, 0.8, smoothstep(0.0, -1.5, v));
	}
	glassy = glass; vec3 n = normalize(NORMAL);
	vec3 warm = mix(vec3(1.0, 0.70, 0.42), vec3(0.82, 0.90, 1.0), step(0.6, h21(vec2(look * 13.0, floor(lit * 9.0)))));
	sun_vis = 1.0 / max(eye_sun, 0.002); ALBEDO = col; ROUGHNESS = rough; METALLIC = 0.0; SPECULAR = 0.0;
	vec3 up = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz); float fres = 0.04 + 0.96 * pow(1.0 - max(dot(n, VIEW), 0.0), 5.0);
	vec3 sky = sky_light * mix(0.6, 1.4, max(dot(reflect(-VIEW, n), up), 0.0));   // glass shows the sky, brighter looking up
	EMISSION = col * (0.0025 + sky_light * (0.55 + 0.45 * max(dot(n, up), 0.0))) + sky * glass * (0.3 + 1.7 * fres) + warm * lit * 0.3 * (0.1 + 0.9 * night) + glowc * glow * (0.04 + 0.5 * night);
}
void light() {
	float nl = dot(NORMAL, LIGHT); if (nl > 0.0) { DIFFUSE_LIGHT += LIGHT_COLOR / PI * nl * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sun_vis : 1.0);
		if (glassy > 0.0) { vec3 h = normalize(LIGHT + VIEW); float nh = max(dot(NORMAL, h), 0.0); SPECULAR_LIGHT += LIGHT_COLOR * ATTENUATION * pow(nh, 220.0) * 7.0 * glassy * (LIGHT_IS_DIRECTIONAL ? sun_vis : 1.0); } }
}
