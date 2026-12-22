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
varying vec3 op; varying vec3 on; varying flat vec4 own; varying flat float fronted; varying flat vec3 cam_o; varying flat float twisted; varying flat float arcp; varying vec3 dims; varying float glassy; varying float sun_vis;
vec3 lin(vec3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float h21(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
void vertex() {
	op = VERTEX; on = NORMAL; cam_o = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz; twisted = COLOR.a < 0.9 ? 1.0 : 0.0; arcp = abs(COLOR.a - 0.92) < 0.01 ? 1.0 : 0.0;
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
// What is seen through a window: the room behind it, cell wide and high and D deep, entered at c on the glass (x across, y up from its floor) along d (z into the room); r numbers the room.
// Its colour, and in e whether that is the ceiling's light.
vec3 room(vec2 c, vec2 cell, vec3 d, float D, float r, out float e) {
	float tx = d.x > 1e-4 ? (cell.x - c.x) / d.x : d.x < -1e-4 ? -c.x / d.x : 1e9, ty = d.y > 1e-4 ? (cell.y - c.y) / d.y : d.y < -1e-4 ? -c.y / d.y : 1e9, tz = D / d.z;
	float t = min(tz, min(tx, ty)); vec3 h = vec3(c, 0.0) + d * t; e = 0.0;
	vec3 wall = fract(r * 3.1) < 0.5 ? vec3(0.62, 0.58, 0.52) : mix(vec3(0.42, 0.5, 0.54), vec3(0.6, 0.48, 0.4), fract(r * 7.3)); vec3 o;
	if (t == tz) {   // the back wall: desks or cabinets along it, now and then a picture or a screen
		o = wall * mix(1.0, 0.4, step(h.y, 0.8) * step(0.3, fract(r * 13.7)));
		if (fract(r * 5.3) > 0.55) { float q = h.x / cell.x; o = mix(o, fract(r * 9.1) < 0.5 ? vec3(0.08, 0.1, 0.13) : vec3(0.5, 0.36, 0.22), step(0.3, q) * step(q, 0.7) * step(1.25, h.y) * step(h.y, 2.0)); }
	} else if (t == tx) { o = wall * 0.78 * mix(1.0, 0.5, step(h.y, 0.9) * step(0.5, fract(r * 17.3)));   // a side wall, a cabinet against it
	} else if (d.y < 0.0) { o = mix(vec3(0.24, 0.21, 0.18), vec3(0.16, 0.18, 0.22), fract(r * 11.9));   // the floor
	} else { float p = step(0.35, fract(h.z / 2.4)) * step(fract(h.z / 2.4), 0.65) * step(0.25 * cell.x, h.x) * step(h.x, 0.75 * cell.x); e = p; o = mix(vec3(0.66), vec3(1.0), p); }   // the ceiling and its panels of light
	return o * mix(1.0, 0.5, h.z / D);   // the far end is darker
}
// The glass of a window, by kind, at c in its cell (as room() takes it): 1 on glass, 0 on wall.
float wmask(int kind, vec2 c, float fh, float px) {
	if (kind == 1) return band(c.y, 1.0, 3.0, px);
	if (kind == 2) return pane(c, vec2(4.2, fh), vec2(sealed > 0.5 ? 1.4 : 2.6, sealed > 0.5 ? 1.1 : 2.1), 0.5, vec2(px));
	if (kind == 3) return pane(c, vec2(6.0, fh), vec2(3.0, 1.9), 0.6, vec2(px));
	if (kind == 5) return band(c.y, 0.8, 3.3, px) * (1.0 - band(mod(c.x, 2.0), 0.0, 0.08, px));
	return 1.0;
}
void fragment() {
	vec3 room_e = vec3(0.0); int kind = int(floor(own.w)); float look = fract(own.w); vec3 base = lin(COLOR.rgb); vec3 col = base; float rough = 0.7, lit = 0.0, glass = 0.0, glow = 0.0; vec3 glowc = vec3(0.75, 0.88, 1.0);
	vec3 pm = op * dims;   // metres from the middle of the footing
	if (on.y > 0.6) {   // roofs: service decks, panel and solar
		vec2 r = pm.xz; float g = h21(floor(r * 0.33) + look * 97.0); col = mix(lin(vec3(0.30, 0.31, 0.32)), lin(vec3(0.40, 0.41, 0.42)), g * 0.5);
		float rpx = max(fwidth(r.x), fwidth(r.y)) + 1e-4, rm = smoothstep(0.2, 0.8, rpx);   // far off, the fine detail melts into its mean
		vec2 sh = vec2(r.x, r.y + floor(r.x / 1.8) * 3.7); float lap = max(band(mod(sh.x, 1.8), 0.0, 0.05, rpx), band(mod(sh.y, 9.0), 0.0, 0.06, rpx));   // membrane in sheets, dark at the laps
		col *= mix(1.0 - 0.35 * lap, 0.97, rm); col *= 0.92 + 0.16 * h21(floor(sh / vec2(1.8, 9.0)) + look * 13.0) * (1.0 - rm);
		float walk = max(band(abs(r.x), 0.0, 0.6, rpx), band(abs(r.y), 0.0, 0.6, rpx)) * (1.0 - rm * 0.6);   // paving slabs to walk on, in a cross through the middle
		float slab = band(mod(r.x + r.y * 0.0, 0.6), 0.0, 0.03, rpx) * band(abs(r.y), 0.0, 0.6, rpx) + band(mod(r.y, 0.6), 0.0, 0.03, rpx) * band(abs(r.x), 0.0, 0.6, rpx);
		col = mix(col, lin(vec3(0.55, 0.54, 0.51)) * (1.0 - 0.3 * slab * (1.0 - rm)), walk);
		float drain = 1.0 - smoothstep(0.12, 0.12 + rpx, length(mod(r + 6.0, 12.0) - 6.0)); col = mix(col, lin(vec3(0.08)), drain * (1.0 - rm));
		if (kind == 3 || kind == 2 && look > 0.5) { float cell = step(0.12, fract(r.x * 0.6)) * step(0.12, fract(r.y * 0.9)); col = mix(col, lin(vec3(0.08, 0.10, 0.16)), cell * 0.85); rough = mix(0.8, 0.25, cell); glass = cell * 0.6; }
		rough = max(rough, 0.6);
	} else if (on.y < -0.6) {   // a soffit, the underside of a deck over a street: composite panels, and long light strips that are always on
		vec2 r = pm.xz; float rpx = max(fwidth(r.x), fwidth(r.y)) + 1e-4; float seam = max(band(mod(r.x, 3.0), 0.0, 0.06, rpx), band(mod(r.y, 12.0), 0.0, 0.08, rpx));
		col = lin(vec3(0.58, 0.60, 0.62)) * (1.0 - 0.3 * seam); rough = 0.5; float strip = band(mod(r.x, 9.0), 4.2, 4.8, rpx) * band(mod(r.y, 12.0), 0.6, 11.4, rpx);
		room_e = vec3(0.85, 0.92, 1.0) * strip * 1.5 + col * 0.06;   /* light of its own, by day as by night */
	} else {
		vec2 rn = normalize(vec2(on.x / max(dims.x, 0.01), on.z / max(dims.z, 0.01))); vec2 t = vec2(-rn.y, rn.x); float face = floor(atan(rn.y, rn.x) * 2.546 + 0.5);
		float u = dot(pm.xz, t) + face * 37.0, v = pm.y - 2.5, H = dims.y - 2.5; float px = max(fwidth(u), fwidth(v)) * 0.75 + 1e-4;
		float fh = kind == 2 || kind == 3 ? 3.2 : 3.9, gnd = kind == 3 ? 3.2 : kind == 2 ? 4.5 : 6.0; if (fronted > 0.5 && v < gnd) discard; float fl = v < gnd ? -1.0 : floor((v - gnd) / fh), fv = v < gnd ? v : mod(v - gnd, fh);
		float k = h21(vec2(floor(u / 2.4), fl) + look * 131.0 + face); float melt = smoothstep(0.35, 1.4, px / 0.9);   // far off, fine detail melts into its mean
		float w = 0.0, avg = 0.5, Wc = 0.0, rec = 0.0, D = 6.0, wy0 = 0.0, wy1 = fh;   // the width of a room, how deep the glass is set, how deep the rooms are, the window's sill and head
		if (kind == 0 || kind == 6) {   // an unbroken curtain of glass: slim vertical fins, a slab edge at each floor carrying a light strip
			float fin = band(mod(u, 1.6), 0.0, 0.07, px), slab = band(fv, 0.0, 0.32, px); w = (1.0 - fin) * (1.0 - slab); avg = 0.85; col = base * 0.9;
			if (mod(fl, 4.0) == 3.0 || kind == 6) glow = max(glow, band(fv, 0.08, 0.2, px) * (1.0 - melt * 0.7));
			if (kind == 6) glowc = vec3(0.55, 0.85, 1.0);
			Wc = 4.8; D = 9.0; wy0 = 0.32;
		} else if (kind == 1) {   // ceramic panel with ribbon glazing: long bands of glass between thick white spandrels, a shadow gap at each panel seam
			w = band(fv, 1.0, 3.0, px); avg = 0.5; float seam = band(mod(u, 4.8), 0.0, 0.05, px) * (1.0 - w); col = mix(col, col * 0.62, seam);
			glow = band(fv, 3.55, 3.66, px) * step(0.55, h21(vec2(look, face)));
			Wc = 4.8; rec = 0.35; D = 7.0; wy0 = 1.0; wy1 = 3.0;
		} else if (kind == 2) {   // dwellings in stacked modules: deep-set glazing, terrace edges, an accent panel here and there
			vec2 c = vec2(mod(u, 4.2), fv); w = pane(c, vec2(4.2, fh), vec2(sealed > 0.5 ? 1.4 : 2.6, sealed > 0.5 ? 1.1 : 2.1), 0.5, vec2(px)); avg = sealed > 0.5 ? 0.12 : 0.35;
			float terr = band(fv, 0.0, 0.22, px); col = mix(col, col * 1.08, terr); float acc = step(0.86, h21(vec2(floor(u / 4.2), floor(fl / 2.0)) + look)); col = mix(col, mix(lin(vec3(0.55, 0.33, 0.22)), lin(vec3(0.25, 0.42, 0.45)), look), acc * (1.0 - w) * 0.8);
			glow = terr * band(fv, 0.06, 0.12, px) * 0.4;
			Wc = 4.2; rec = 0.3; D = 5.0; wy0 = 0.5; wy1 = sealed > 0.5 ? 1.6 : 2.6;
		} else if (kind == 3) {   // low homes: a wide window each, a lit lintel strip
			vec2 c = vec2(mod(u, 6.0), fv); w = pane(c, vec2(6.0, fh), vec2(3.0, 1.9), 0.6, vec2(px)); avg = 0.2; glow = band(fv, 2.65, 2.72, px) * 0.6; Wc = 6.0; rec = 0.15; D = 4.5; wy0 = 0.6; wy1 = 2.5;
		} else if (kind == 4) {   // works: ribbed composite sheet, a high clerestory, a light strip at the eaves, big doors
			float rib = 0.5 + 0.5 * cos(u * 6.2831853 / 0.6); col *= mix(0.9, 1.06, mix(rib, 0.5, melt)); w = band(v, H - 2.6, H - 1.4, px); avg = 0.08; glow = band(v, H - 0.7, H - 0.5, px);
			if (v < 6.0 && mod(u, 30.0) < 8.0) col *= 0.5;
		} else if (kind == 5) {   // the podium: a glazed street front, then a deep blank band where its signs run
			bool media = fl == 0.0 && look < 0.55;   // over the shops, half the podiums carry a wall of screens; the rest are glazed in ribbons
			if (v < gnd - 0.8) w = 1.0 - band(mod(u, 6.0), 0.0, 0.12, px);
			else if (media) {   // each screen 12 m wide shows one advert at a time, changing every half minute: in one of four layouts (a lit shape and its ring, stripes sliding by a headline, a world and its ring, a grid of tiles), in two colours, with lines of text
				float pan = band(mod(u, 12.0), 0.15, 11.85, px) * band(fv, 0.3, 3.6, px); float sl = floor(u / 12.0), ad = floor(secs / 30.0 + h21(vec2(sl, look)) * 7.0); float hh = h21(vec2(sl, ad) + look);
				vec3 hue = hh < 0.25 ? vec3(0.15, 0.45, 1.0) : hh < 0.5 ? vec3(1.0, 0.55, 0.15) : hh < 0.7 ? vec3(0.1, 0.9, 0.75) : hh < 0.85 ? vec3(0.95, 0.25, 0.55) : vec3(0.9, 0.92, 1.0);
				vec2 q = vec2(mod(u, 12.0), fv); float h2 = h21(vec2(ad + 5.0, sl - look)); int lay = int(h2 * 4.0); vec3 hue2 = hue.zxy * 0.8 + 0.1;   /* four layouts, a second colour from the first */
				float t = secs - (ad - h21(vec2(sl, look)) * 7.0) * 30.0, swap = smoothstep(0.0, 0.5, t) * smoothstep(30.0, 29.5, t);   /* seconds into this advert; dark for a moment between adverts */
				float txt = band(q.y, 0.7, 0.95, px) * band(q.x, 1.0, 1.0 + 3.0 + 4.0 * hh, px) + band(q.y, 1.15, 1.3, px) * band(q.x, 1.0, 4.0 + 3.0 * fract(hh * 7.0), px); vec3 sc;
				if (lay == 0) { vec2 cen = vec2(3.0 + 6.0 * h21(vec2(ad, sl + 3.0)) + sin(secs * 0.2 + sl) * 0.8, 1.9); float r = length((q - cen) * vec2(0.6, 1.0)); float ring = smoothstep(0.12, 0.0, abs(r - 1.1 - 0.08 * sin(secs * 1.3))); sc = mix(hue * 0.1, hue2 * 0.25, q.y / 3.6) + hue * (smoothstep(1.4, 0.3, r) * 0.9 + ring * 1.2); }
				else if (lay == 1) { float st = step(0.5, fract((q.x + q.y * 0.7 - secs * 0.6) / 1.4)) * band(q.x, 6.5, 11.6, px); sc = hue * 0.08 + hue2 * st * 0.55; txt = band(q.y, 1.6, 2.5, px) * band(q.x, 0.9, 5.8, px) * (0.7 + 0.3 * step(0.15, fract(q.x / 0.55))) + band(q.y, 0.8, 1.0, px) * band(q.x, 0.9, 4.0, px); sc += hue * band(q.y, 2.75, 3.25, px) * band(q.x, 0.9, 1.4, px); }
				else if (lay == 2) { vec2 pl = vec2(8.0 + sin(secs * 0.15 + sl), 2.0); float r = length(q - pl); float disc = smoothstep(1.05, 0.95, r), lit = clamp(dot(normalize(q - pl + 1e-4), vec2(-0.7, 0.7)) * 0.5 + 0.5, 0.0, 1.0); vec2 e = (q - pl) * vec2(0.45, 2.6); float ringe = smoothstep(0.1, 0.0, abs(length(e) - 0.75)) * step(0.0, (q.y - pl.y) + (r > 1.0 ? 9.0 : 0.0));
					sc = mix(hue2 * 0.35, hue * 0.06, smoothstep(0.0, 3.6, q.y)) * (1.0 - disc) + hue * disc * (0.15 + 1.1 * lit) + vec3(1.0) * ringe * 0.8 * (1.0 - disc * step(q.y, pl.y)); }
				else { vec2 cell = floor((q - vec2(6.2, 0.4)) / vec2(1.4, 1.5)); float in_ = band(q.x, 6.2, 11.8, px) * band(q.y, 0.4, 3.4, px) * band(fract((q.x - 6.2) / 1.4), 0.06, 0.94, px) * band(fract((q.y - 0.4) / 1.5), 0.06, 0.94, px); float lt = step(0.5, fract(h21(cell + ad) + secs * 0.25));
					sc = hue * 0.07 + mix(hue, hue2, h21(cell + 9.0)) * in_ * (0.25 + 0.75 * lt); }
				sc = (sc + vec3(1.0) * txt * 0.9) * swap * (0.94 + 0.06 * step(0.5, fract(q.y * 9.0)));   /* and the faint lines of the panel */ col = mix(col, lin(vec3(0.03)), pan); glow = max(glow, pan * (1.0 - melt * 0.4) * (4.0 - 3.0 * night)); glowc = mix(glowc, sc, pan); }
			else { w = wmask(5, vec2(mod(u, 6.0), fv), fh, px); Wc = 6.0; rec = 0.4; D = 8.0; wy0 = 0.8; wy1 = 3.3; }
			avg = 0.4; float strip = band(v, gnd - 0.55, gnd - 0.25, px) * 0.8; if (strip > glow) { glow = strip; glowc = mix(vec3(1.0, 0.72, 0.42), vec3(0.6, 0.9, 1.0), step(0.5, look)); }
		} else {   // a spire: plated, with the beacon at its tip
			col = base; w = 0.0; float tip = smoothstep(dims.y * 0.93, dims.y * 0.95, pm.y); glow = tip * (0.5 + 0.5 * step(0.5, fract(secs * 0.5 + look))) * 3.0; glowc = vec3(1.0, 0.15, 0.1);
		}
		if (arcp > 0.5) {   // a part of an arcology: a lit edge round every tier, a seam of light up its faces every 48 m, and by night more of it lived in
			float edge = max(band(v, H - 3.4, H - 0.6, px), band(v, -2.3, -0.3, px)), seam = band(mod(u, 48.0), 0.0, 1.8, px);
			if (max(edge, seam) > glow) { glow = max(edge * 4.0, seam * 2.5) * (1.0 + melt); glowc = vec3(0.6, 0.9, 1.0); }
		}
		float share = mix(0.02, arcp > 0.5 ? 0.45 : 0.22, night) * (kind == 4 ? 0.2 : 1.0);
		// near the eye each window shows its room (interior mapping), the glass set back in a reveal; further off the windows keep their mean, lit or not, as before
		vec3 inside = vec3(0.0); float ins = Wc > 0.0 && twisted < 0.5 ? 1.0 - smoothstep(0.1, 0.45, px) : 0.0, rev = 0.0, gl = w;
		if (ins > 0.0 && w > 0.001) {
			vec3 dm = normalize(pm - cam_o * dims); vec3 d = vec3(dot(dm.xz, t), dm.y, -dot(dm.xz, rn));
			if (d.z > 0.02) {
				vec2 c = vec2(mod(u, Wc), fv), cg = c + d.xy * (rec / d.z); float wg = rec > 0.0 ? wmask(kind, cg, fh, px) : 1.0; rev = w * (1.0 - wg); gl = w * wg;
				float rr = h21(vec2(floor(u / Wc), fl) + look * 57.0 + face * 3.0), e; vec3 rc = room(clamp(cg, vec2(0.0), vec2(Wc, fh)), vec2(Wc, fh), d, D, rr, e);
				float bl = step(0.5, fract(rr * 23.1)) * (0.1 + 0.55 * fract(rr * 41.7)); float blind = step(wy1 - bl * (wy1 - wy0), cg.y); rc = mix(rc, vec3(0.78, 0.75, 0.68), blind);
				vec3 rw = mix(vec3(1.0, 0.74, 0.48), vec3(0.85, 0.92, 1.0), step(0.6, fract(rr * 91.3))); float on_ = step(1.0 - share, rr);
				inside = rc * (sky_light * 1.8 + 0.01) * (1.0 - 0.95 * night) + rc * rw * on_ * (0.25 + 1.1 * e) * (0.15 + 0.85 * night) * (1.0 - blind * 0.5);
			} else gl = 0.0;
		}
		if (sealed > 0.5 && kind != 0 && kind != 6) { w *= 0.55; gl *= 0.55; rev *= 0.55; avg *= 0.55; }
		// further off, the windows of a floor still read as one band of glass between its spandrels: floors stay plain to see a kilometre away, and only melt into the mean when a floor is a few pixels high
		float span = max(wy1 - wy0, 0.3), mid = wy1 - wy0 < fh - 0.01 ? band(fv, wy0, wy1, px) * min(avg * fh / span, 1.0) : avg, melt2 = smoothstep(fh * 0.18, fh * 0.5, px);
		w = mix(w, mix(mid, avg, melt2), melt); glow *= 1.0 - melt * 0.5;
		// the crown of a tall building: a lit band at the top
		if (dims.y > 60.0 && kind < 2) glow = max(glow, band(v, H - 1.2, H - 0.5, px) * 1.6);
		vec3 tint = kind == 0 || kind == 6 ? mix(lin(vec3(0.30, 0.40, 0.48)), lin(vec3(0.38, 0.42, 0.40)), look) : lin(vec3(0.16, 0.19, 0.22));
		lit = step(1.0 - share, k) * w * (0.4 + 0.6 * fract(k * 7.31)) * (1.0 - ins); lit = mix(lit, share * avg * 0.7, melt);
		float wn = mix(w, gl, ins); vec3 wallc = col * (0.95 + 0.07 * h21(vec2(fl, look * 77.0)));
		col = mix(wallc, tint * (1.0 - 0.5 * ins), wn); col = mix(col, wallc * 0.5, rev * ins); glass = wn; rough = mix(0.55, 0.06, wn); room_e = inside * gl * ins;
		col *= mix(1.0, 0.8, smoothstep(0.0, -1.5, v));
	}
	glassy = glass; vec3 n = normalize(NORMAL);
	vec3 warm = mix(vec3(1.0, 0.70, 0.42), vec3(0.82, 0.90, 1.0), step(0.6, h21(vec2(look * 13.0, floor(lit * 9.0)))));
	sun_vis = 1.0 / max(eye_sun, 0.002); ALBEDO = col; ROUGHNESS = rough; METALLIC = 0.0; SPECULAR = 0.0;
	vec3 up = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz); float fres = 0.04 + 0.96 * pow(1.0 - max(dot(n, VIEW), 0.0), 5.0);
	vec3 sky = sky_light * mix(0.6, 1.4, max(dot(reflect(-VIEW, n), up), 0.0));   // glass shows the sky, brighter looking up
	EMISSION = col * (0.0025 + sky_light * (0.55 + 0.45 * max(dot(n, up), 0.0))) + sky * glass * (0.3 + 1.7 * fres) + warm * lit * 0.3 * (0.1 + 0.9 * night) + glowc * glow * (0.04 + 0.5 * night) + room_e * (1.0 - fres);
}
void light() {
	float nl = dot(NORMAL, LIGHT); if (nl > 0.0) { DIFFUSE_LIGHT += LIGHT_COLOR / PI * nl * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sun_vis : 1.0);
		if (glassy > 0.0) { vec3 h = normalize(LIGHT + VIEW); float nh = max(dot(NORMAL, h), 0.0); SPECULAR_LIGHT += LIGHT_COLOR * ATTENUATION * pow(nh, 220.0) * 7.0 * glassy * (LIGHT_IS_DIRECTIONAL ? sun_vis : 1.0); } }
}
