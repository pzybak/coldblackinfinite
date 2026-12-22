// A city's traffic (client/src/TrafficView.cs). Each instance is a slot: a place in the beat on one stretch of lane, its frame X the way the lane runs, Y up, Z to its right, at the start of the stretch.
// COLOR: lane offset / 16, 0.5 + slope * 20, how built up the city is there, the lane's salt. INSTANCE_CUSTOM: the slot's place in the beat (m), which car it holds at beat nought, how that counts with the beats, where the lane turns round (m; 1e6 for nowhere).
// The car is moved along by the clock here; whether there is one, and its paint, come from a hash of which car it is, so one that turns round keeps its looks.
shader_type spatial;
render_mode ambient_light_disabled, cull_disabled;
uniform bool air = false;
uniform int model = -1; uniform int models = 1;   // which of the modelled bodies this set draws, of how many (each car picks one from its hash); -1 draws every car
uniform float tau = 0.0;   // seconds into the beat
uniform float per = 0.0;   // which beat (modulo 65536)
uniform vec3 sky_light = vec3(0.0); uniform float eye_sun = 1.0; uniform float night = 0.0;
uniform vec4 obst[4]; uniform int obsts = 0;   // people's own vehicles in the streets near the eye: where (world), and half their width; cars swing out round them
varying flat vec3 paint; varying flat float part; varying float sun_vis; varying flat float glow;
vec3 lin(vec3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
uint hsh(uint x) { x ^= x >> 16u; x *= 0x7feb352du; x ^= x >> 15u; x *= 0x846ca68bu; x ^= x >> 16u; return x; }
void vertex() {
	vec4 cu = INSTANCE_CUSTOM; float v = air ? 36.0 : 12.0;
	float id = cu.y + cu.z * per; uint h = hsh(uint(int(id)) * 2654435761u ^ uint(int(COLOR.a * 4096.0)) * 40503u ^ uint(int(cu.x)) * 9176u); float r1 = float(h & 65535u) / 65535.0, r2 = float((h >> 16u) & 255u) / 255.0, r3 = float(h >> 24u) / 255.0;
	float show = step(r1, COLOR.b * (air ? 0.55 : 1.15)); if (model >= 0 && int(hsh(h ^ 0x9e3779b9u) % uint(models)) != model) show = 0.0;
	float x = cu.x + v * tau, lat = COLOR.r * 16.0; vec2 pos = vec2(x, lat), fwd = vec2(1.0, 0.0);
	if (cu.w < 1e5) {   /* turning round in the crossing at the end: a U across the street, then back down the other side, the same distance on */
		float e = x - cu.w, L = 8.0;
		if (e >= L) { pos = vec2(cu.w - e, -lat); fwd = vec2(-1.0, 0.0); }
		else if (e > -L) { float th = 1.5707963 * (e / L + 1.0); pos = vec2(cu.w - L + (L - 1.0) * sin(th), lat * cos(th)); fwd = normalize(vec2((L - 1.0) * cos(th), -lat * sin(th)) + vec2(1e-4, 0.0)); }
	}
	if (!air) for (int i = 0; i < obsts; i++) {   /* round a rover, bike or hauler standing or driven in its lane: out to the side as it comes up, and back after it has passed */
		vec3 o = transpose(mat3(MODEL_MATRIX)) * (obst[i].xyz - MODEL_MATRIX[3].xyz); float d = pos.x - o.x, s = pos.y - o.z, need = obst[i].w + 1.4;
		if (abs(s) < need && abs(o.y) < 8.0 && d > -18.0 && d < 10.0) { float w = smoothstep(-18.0, -6.0, d) * (1.0 - smoothstep(4.0, 10.0, d)); pos.y += (s < 0.0 ? -1.0 : 1.0) * (need - abs(s)) * w; }
	}
	vec3 p = VERTEX; float len = air ? 1.0 : mix(0.9, 1.12, r3); p.x *= len;
	VERTEX = vec3(fwd.x * p.x - fwd.y * p.z, p.y, fwd.y * p.x + fwd.x * p.z) + vec3(pos.x, (COLOR.g - 0.5) / 20.0 * pos.x, pos.y); VERTEX *= show;
	NORMAL = vec3(fwd.x * NORMAL.x - fwd.y * NORMAL.z, NORMAL.y, fwd.y * NORMAL.x + fwd.x * NORMAL.z);
	vec3 pal[8] = { vec3(0.92, 0.92, 0.90), vec3(0.75, 0.77, 0.79), vec3(0.20, 0.21, 0.23), vec3(0.12, 0.42, 0.46), vec3(0.78, 0.72, 0.60), vec3(0.55, 0.12, 0.10), vec3(0.85, 0.86, 0.88), vec3(0.30, 0.34, 0.42) };
	paint = lin(pal[int(r2 * 7.99)]); part = UV.x; glow = r3;
}
void fragment() {
	vec3 col = paint; float rough = 0.35, gl = 0.0; vec3 em = vec3(0.0);
	if (part > 0.5 && part < 1.5) { col = lin(vec3(0.05, 0.07, 0.09)); rough = 0.1; gl = 1.0; }
	else if (part > 1.5 && part < 2.5) { col = vec3(0.9); em = vec3(1.0, 0.97, 0.9) * (0.4 + 5.0 * night); }
	else if (part > 2.5 && part < 3.5) { col = vec3(0.3, 0.02, 0.02); em = vec3(1.0, 0.05, 0.03) * (0.2 + 2.5 * night); }
	else if (part > 4.5 && part < 5.5) { col = lin(vec3(0.06, 0.065, 0.07)); rough = 0.5; }   // trim
	else if (part > 5.5 && part < 6.5) { col = lin(vec3(0.035)); rough = 0.9; }   // tyres
	else if (part > 6.5) { col = lin(vec3(0.55, 0.57, 0.6)); rough = 0.3; }   // hubs and fans
	else if (part > 3.5) { col = vec3(0.05); em = (air ? vec3(0.3, 0.8, 1.0) : mix(vec3(0.3, 0.8, 1.0), vec3(1.0, 0.7, 0.35), step(0.5, glow))) * (0.05 + 1.6 * night); }
	vec3 n = NORMAL; vec3 up = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz); float fres = 0.04 + 0.96 * pow(1.0 - max(dot(n, VIEW), 0.0), 5.0);
	sun_vis = 1.0 / max(eye_sun, 0.002); ALBEDO = col; ROUGHNESS = rough; METALLIC = 0.0; SPECULAR = 0.5;
	EMISSION = col * (0.0025 + sky_light * (0.55 + 0.45 * max(dot(n, up), 0.0))) + sky_light * gl * (0.3 + 1.7 * fres) + em;
}
void light() {
	float nl = dot(NORMAL, LIGHT); if (nl > 0.0) DIFFUSE_LIGHT += LIGHT_COLOR / PI * nl * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? sun_vis : 1.0);
}
